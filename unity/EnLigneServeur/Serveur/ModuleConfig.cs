using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Apis.Extensions;
using Unity.Services.CloudCode.Core;

namespace Kickdrive.EnLigne.Serveur
{
    /// <summary>Services injectés dans les fonctions du module.</summary>
    public class ModuleConfig : ICloudCodeSetup
    {
        public void Setup(ICloudCodeConfig config)
        {
            config.AddGameApiClient();
            config.Dependencies.AddSingleton<IMoteurMatch>(new MoteurSimplifie());   // à remplacer par le moteur de Kickdrive.Coeur (U1)
            config.Dependencies.AddSingleton(new HttpClient());
        }
    }
}
