using System.Linq;
using UnityEngine;

namespace CityLab.Lab
{
    [DefaultExecutionOrder(-10000)]
    public sealed class PlayerSessionBootstrap : MonoBehaviour
    {
        public GameObject playerPrefab;
        public SceneActivityScope scope;

        void Awake()
        {
            var local = gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<FirstPersonMotor>(true)).FirstOrDefault();
            if (SceneTransitionService.Instance)
            {
                if (local && local != SceneTransitionService.Instance.Player)
                { local.gameObject.SetActive(false); Destroy(local.gameObject); }
                if (scope != SceneTransitionService.Instance.Current) scope.SetPaused(true);
                return;
            }
            if (!local)
            {
                var go = Instantiate(playerPrefab, scope.arrival.position, scope.arrival.rotation);
                local = go.GetComponent<FirstPersonMotor>();
            }
            var service = new GameObject("PlayerSession").AddComponent<SceneTransitionService>();
            service.Initialize(local, scope);
        }
    }
}
