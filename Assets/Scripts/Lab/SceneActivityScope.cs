using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using CityLab.Traffic;

namespace CityLab.Lab
{
    public sealed class SceneActivityScope : MonoBehaviour
    {
        public bool isLaboratory;
        public Transform arrival;
        public Material skybox;
        public Light sun;
        public Color ambientSky, ambientEquator, ambientGround, fogColor;
        public bool fog;
        public float fogStart, fogEnd;
        public AmbientMode ambientMode;
        public bool Paused { get; private set; }
        readonly List<Action> restore = new List<Action>();

        IEnumerable<T> Components<T>() where T : Component => gameObject.scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true));

        public void SetPaused(bool paused)
        {
            if (Paused == paused) return;
            Paused = paused;
            if (!paused)
            {
                foreach (var action in restore) action();
                restore.Clear();
                return;
            }
            foreach (var item in Components<CarAI>())
            { bool old = item.ExternalSimulation; item.ExternalSimulation = true; restore.Add(() => { if (item) item.ExternalSimulation = old; }); }
            foreach (var item in Components<PedestrianAI>())
            { bool old = item.ExternalSimulation; item.ExternalSimulation = true; restore.Add(() => { if (item) item.ExternalSimulation = old; }); }
            foreach (var item in Components<TrainController>())
            { bool old = item.ExternalSimulation; item.ExternalSimulation = true; restore.Add(() => { if (item) item.ExternalSimulation = old; }); }
            foreach (var item in Components<TrafficLightController>())
            { bool old = item.ExternalSimulation; item.ExternalSimulation = true; restore.Add(() => { if (item) item.ExternalSimulation = old; }); }
            foreach (var item in Components<VehicleWheels>()) Hide(item);
            foreach (var item in Components<DynamicCityHUD>()) Hide(item);
            foreach (var item in Components<WalkthroughHUD>()) Hide(item);
            foreach (var item in Components<Light>()) Hide(item);
            foreach (var item in Components<Volume>()) Hide(item);
            foreach (var item in Components<Renderer>())
            { bool old = item.enabled; item.enabled = false; restore.Add(() => { if (item) item.enabled = old; }); }
            foreach (var item in Components<Animator>())
            { float old = item.speed; item.speed = 0; restore.Add(() => { if (item) item.speed = old; }); }
            foreach (var item in Components<Rigidbody>().Where(r => !r.isKinematic))
            {
                Vector3 velocity = item.linearVelocity, angular = item.angularVelocity;
                bool sleeping = item.IsSleeping(); item.isKinematic = true;
                restore.Add(() => { if (!item) return; item.isKinematic = false; item.linearVelocity = velocity; item.angularVelocity = angular; if (sleeping) item.Sleep(); });
            }
        }

        void Hide(Behaviour item)
        {
            bool old = item.enabled; item.enabled = false;
            restore.Add(() => { if (item) item.enabled = old; });
        }

        public void ApplyEnvironment()
        {
            RenderSettings.skybox = skybox; RenderSettings.sun = sun;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
            RenderSettings.ambientLight = ambientSky;
            RenderSettings.fog = fog; RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
        }
    }
}
