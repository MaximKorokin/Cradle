using System.Globalization;
using UnityEngine;
using VContainer.Unity;

namespace Assets._Game.Scripts.Infrastructure.App
{
    public sealed class AppBootstrap : IStartable
    {
        public void Start()
        {
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            Application.targetFrameRate = 60;
        }
    }
}
