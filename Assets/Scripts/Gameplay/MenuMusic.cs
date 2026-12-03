using UnityEngine;
using UnityEngine.SceneManagement;

namespace ODS14.Gameplay
{
    internal static class MenuMusic
    {
        private const float Volume = .55f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MainMenu") return;
            var clip = Resources.Load<AudioClip>("ExpeditionMusic/MenuPrologue");
            if (clip == null) return;

            var music = new GameObject("Música del menú y prólogo");
            SceneManager.MoveGameObjectToScene(music, scene);
            var source = music.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = true;
            source.volume = Volume;
            source.clip = clip;
            source.Play();
        }
    }
}
