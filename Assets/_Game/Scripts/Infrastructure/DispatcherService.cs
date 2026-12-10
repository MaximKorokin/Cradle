using System;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Game.Scripts.Infrastructure
{
    public sealed class DispatcherService : IDisposable, ITickable, ILateTickable, IFixedTickable
    {
        public event Action<float> Ticked;
        public event Action<float> LateTicked;
        public event Action<float> FixedTicked;

        public event Action<float> CanvasesWillRender;

        public DispatcherService()
        {
            Canvas.willRenderCanvases += OnWillRenderCanvases;
        }

        public void Dispose()
        {
            Canvas.willRenderCanvases -= OnWillRenderCanvases;
        }

        private void OnWillRenderCanvases()
        {
            CanvasesWillRender?.Invoke(Time.deltaTime);
        }

        public void FixedTick()
        {
            FixedTicked?.Invoke(Time.fixedDeltaTime);
        }

        public void Tick()
        {
            Ticked?.Invoke(Time.deltaTime);
        }

        public void LateTick()
        {
            LateTicked?.Invoke(Time.deltaTime);
        }
    }
}
