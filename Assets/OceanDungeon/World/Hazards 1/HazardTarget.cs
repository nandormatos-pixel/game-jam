using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;

namespace OceanDungeon.World
{
    [DefaultExecutionOrder(500)]
    [RequireComponent(typeof(Rigidbody2D))]
    [DisallowMultipleComponent]
    public sealed class HazardTarget : MonoBehaviour
    {
        internal static readonly List<HazardTarget> Active = new List<HazardTarget>();
        [SerializeField] private bool automaticMovement = true;
        [SerializeField] private bool useDebugHealth = true;
        [SerializeField, Min(1)] private float debugMaxHealth = 100f;
        [SerializeField] private UnityEvent<float> onDamage = new UnityEvent<float>();
        [Header("Real player health (optional explicit reference)")]
        [SerializeField] private MonoBehaviour realHealth;
        [SerializeField] private bool autoConnectPlayerHealth = true;
        private Rigidbody2D body;
        private Action<float> applyDamage;
        private Func<bool> aliveCheck;
        private float fractionalDamage;
        public float DebugHealth { get; private set; }
        public float DebugMaxHealth => debugMaxHealth;
        public bool UsesDebugHealth => useDebugHealth;
        public bool IsAlive => (aliveCheck == null || aliveCheck()) && (!useDebugHealth || DebugHealth > 0);
        public Vector2 Position => body.position;
        public UnityEvent<float> OnDamage => onDamage;
        public bool HasDirectHealthBinding => applyDamage != null;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            DebugHealth = debugMaxHealth;
            if (autoConnectPlayerHealth || realHealth != null) TryConnectHealth();
        }
        private void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        private void OnDisable() { Active.Remove(this); }

        // Called by the room spawner. Only the known test motor is safe in automatic mode.
        public void ConfigureForWorldPlayer()
        {
            if (GetComponent<WorldTestPlayer>() != null) return;
            automaticMovement = false;
            useDebugHealth = false;
            if (applyDamage == null && (autoConnectPlayerHealth || realHealth != null)) TryConnectHealth();
            if (applyDamage == null && !HasInspectorListener())
                Debug.LogWarning("HazardTarget: no direct or Inspector health connection found. Wire On Damage to PlayerHealth or call BindHealth. Verify any runtime listener. For movement call ModifyVelocity in PlayerController.", this);
        }

        // Preferred typed integration when the exact PlayerHealth API is known.
        // Direct binding replaces the damage UnityEvent route, preventing double hits.
        public void BindHealth(Action<float> damageReceiver, Func<bool> isAlive = null)
        {
            applyDamage = damageReceiver ?? throw new ArgumentNullException(nameof(damageReceiver));
            aliveCheck = isAlive;
            useDebugHealth = false;
            fractionalDamage = 0f;
        }
        public void UseManualMovement() { automaticMovement = false; }
        private bool HasInspectorListener()
        {
            if (onDamage == null) return false;
            for (int i=0;i<onDamage.GetPersistentEventCount();i++)
                if(onDamage.GetPersistentTarget(i)!=null && !string.IsNullOrEmpty(onDamage.GetPersistentMethodName(i)) && onDamage.GetPersistentListenerState(i)!=UnityEventCallState.Off) return true;
            return false;
        }

        // Compatibility fallback: no compile-time reference to the teammate's scripts.
        // Only the named PlayerHealth component or the explicit reference is inspected.
        private void TryConnectHealth()
        {
            if(applyDamage!=null)return;
            if(HasInspectorListener()) { useDebugHealth=false; return; }
            if(realHealth==null && autoConnectPlayerHealth)
            {
                foreach(var component in GetComponentsInChildren<MonoBehaviour>(true))
                    if(component!=null && component.GetType().Name=="PlayerHealth") { realHealth=component;break; }
            }
            if(realHealth==null)return;
            useDebugHealth=false;
            automaticMovement=false;
            var type=realHealth.GetType();
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public;
            foreach(string name in new[]{"TakeDamage","ApplyDamage","ReceiveDamage","Damage"})
            {
                foreach(Type numberType in new[]{typeof(float),typeof(int)})
                {
                    var method=type.GetMethod(name,flags,null,new[]{numberType},null);
                    if(method==null || method.ContainsGenericParameters || method.ReturnType!=typeof(void))continue;
                    var target=realHealth;
                    Action<float> receiver;
                    if(numberType==typeof(float))
                        receiver=amount=>{if(target!=null)method.Invoke(target,new object[]{amount});};
                    else
                        receiver=amount=>{
                            if(target==null)return;
                            fractionalDamage+=amount;
                            int whole=Mathf.FloorToInt(fractionalDamage+0.00001f);
                            if(whole<=0)return;
                            fractionalDamage-=whole;
                            method.Invoke(target,new object[]{whole});
                        };
                    BindHealth(receiver, FindAliveCheck(target));
                    Debug.Log("HazardTarget connected to "+type.Name+"."+name+"("+numberType.Name+")",this);
                    return;
                }
            }
            Debug.LogWarning("HazardTarget found "+type.Name+" but no supported public void damage method (float/int). Configure On Damage or BindHealth with the actual API.",this);
        }
        private static Func<bool> FindAliveCheck(MonoBehaviour target)
        {
            var type=target.GetType();
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public;
            foreach(string name in new[]{"IsAlive","IsDead"})
            {
                var prop=type.GetProperty(name,flags);
                if(prop!=null && prop.PropertyType==typeof(bool) && prop.CanRead && prop.GetIndexParameters().Length==0)
                    return ()=>target!=null && ((bool)prop.GetValue(target)==(name=="IsAlive"));
                var field=type.GetField(name,flags);
                if(field!=null && field.FieldType==typeof(bool))
                    return ()=>target!=null && ((bool)field.GetValue(target)==(name=="IsAlive"));
            }
            foreach(string name in new[]{"CurrentHealth","Health","CurrentHP"})
            {
                var prop=type.GetProperty(name,flags);
                if(prop!=null && prop.CanRead && prop.GetIndexParameters().Length==0 && (prop.PropertyType==typeof(float)||prop.PropertyType==typeof(int)))
                    return ()=>target!=null && Convert.ToSingle(prop.GetValue(target))>0f;
                var field=type.GetField(name,flags);
                if(field!=null && (field.FieldType==typeof(float)||field.FieldType==typeof(int)))
                    return ()=>target!=null && Convert.ToSingle(field.GetValue(target))>0f;
            }
            return ()=>target!=null; // Actual health script remains responsible for death.
        }

        // Use the independent motor velocity; never feed back the previous hazard velocity.
        public Vector2 ModifyVelocity(Vector2 motorVelocity)
        {
            if (!IsAlive) return Vector2.zero;
            float slow=1f; Vector2 flow=Vector2.zero;
            foreach (var area in HazardArea.Active)
            {
                if (area==null || !area.Contains(Position)) continue;
                area.ModifyMovement(ref slow,ref flow);
            }
            return motorVelocity*slow+Vector2.ClampMagnitude(flow,5f);
        }
        private void FixedUpdate()
        {
            if(!automaticMovement || body.bodyType==RigidbodyType2D.Static)return;
#if UNITY_6000_0_OR_NEWER
            body.linearVelocity=ModifyVelocity(body.linearVelocity);
#else
            body.velocity=ModifyVelocity(body.velocity);
#endif
        }
        public void ReceiveDamage(float amount)
        {
            if(!IsAlive || amount<=0f)return;
            if(applyDamage!=null) { applyDamage(amount); return; }
            if(useDebugHealth)DebugHealth=Mathf.Max(0,DebugHealth-amount);
            onDamage?.Invoke(amount);
        }
        public void ResetDebugHealth() { DebugHealth=debugMaxHealth; }
    }
}
