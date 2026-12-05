using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CityLab.Lab
{
    public sealed class SceneTransitionService : MonoBehaviour
    {
        public static SceneTransitionService Instance { get; private set; }
        public FirstPersonMotor Player { get; private set; }
        public SceneActivityScope Current { get; private set; }
        public bool Busy { get; private set; }
        public int CompletedTransitions { get; private set; }
        public string Message { get; private set; }
        float cooldownUntil, fade;
        void Awake() { Instance = this; DontDestroyOnLoad(gameObject); }
        void OnDestroy() { if (Instance == this) Instance = null; }
        public void Initialize(FirstPersonMotor player, SceneActivityScope current)
        {
            Player = player; Current = current;
            player.transform.SetParent(null); DontDestroyOnLoad(player.gameObject);
            player.SetRespawn(player.transform.position, player.transform.rotation);
            current.ApplyEnvironment();
        }
        public bool TryTravel(string destination)
        {
            if(CityLab.EngineInspection.EngineInspectionSession.Current)return false;
            if (Busy || Time.unscaledTime < cooldownUntil || destination == Current.gameObject.scene.name) return false;
            if (!Application.CanStreamedLevelBeLoaded(destination)) { Message = "Локация недоступна"; return false; }
            var pickup = Player.GetComponent<PlayerPickup>();
            if (pickup && !pickup.TryRelease()) { Message = "Освободите место, чтобы отпустить предмет"; return false; }
            Busy = true; Message = null; StartCoroutine(Travel(destination)); return true;
        }
        IEnumerator Fade(float target)
        {
            while (Mathf.Abs(fade - target) > .001f)
            { fade = Mathf.MoveTowards(fade, target, Time.unscaledDeltaTime / .2f); yield return null; }
        }
        IEnumerator Travel(string destination)
        {
            var input = Player.GetComponent<CityInputReader>();
            var look = Player.GetComponent<FirstPersonLook>();
            bool motorEnabled = Player.enabled, lookEnabled = look.enabled, captured = input.Captured;
            input.Suspended = true; Player.enabled = false; look.enabled = false;
            yield return Fade(1);
            var scene = SceneManager.GetSceneByName(destination);
            if (!scene.isLoaded)
            {
                AsyncOperation operation = null;
                try { operation = SceneManager.LoadSceneAsync(destination, LoadSceneMode.Additive); }
                catch (System.Exception exception) { Message = "Ошибка загрузки: " + exception.Message; }
                if (operation != null) yield return operation;
                scene = SceneManager.GetSceneByName(destination);
            }
            var target = scene.IsValid() && scene.isLoaded ? scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SceneActivityScope>(true)).FirstOrDefault() : null;
            if (target && target.arrival)
            {
                Current.SetPaused(true); SceneManager.SetActiveScene(scene);
                target.SetPaused(false); target.ApplyEnvironment();
                Player.Teleport(target.arrival.position, target.arrival.rotation);
                Player.SetRespawn(target.arrival.position, target.arrival.rotation); look.ResetPitch();
                Current = target; CompletedTransitions++;
            }
            else Message = "Переход отменён: точка появления недоступна";
            yield return Fade(0);
            Player.enabled = motorEnabled; look.enabled = lookEnabled; input.Suspended = false; input.SetCapture(captured);
            cooldownUntil = Time.unscaledTime + 1; Busy = false;
        }
        void OnGUI()
        {
            if (fade > 0) { var old = GUI.color; GUI.color = new Color(0, 0, 0, fade); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = old; }
            if (!string.IsNullOrEmpty(Message)) GUI.Label(new Rect(24, Screen.height - 75, 700, 25), Message);
        }
    }
}
