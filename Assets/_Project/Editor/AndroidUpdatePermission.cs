using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace SovereignOfAshes.EditorTools
{
    /// <summary>
    /// Acrescenta ao AndroidManifest do jogo a permissão <c>REQUEST_INSTALL_PACKAGES</c>, que o Android exige para um app
    /// abrir o instalador de pacotes. É ela que permite o botão "ATUALIZAR AGORA" do jogo instalar a versão nova por cima
    /// da atual (o jogador ainda precisa liberar "instalar desta fonte" uma vez e confirmar a instalação na tela do sistema).
    /// </summary>
    public sealed class AndroidUpdatePermission : IPostGenerateGradleAndroidProject
    {
        private const string Permission = "android.permission.REQUEST_INSTALL_PACKAGES";
        private const string AndroidNamespace = "http://schemas.android.com/apk/res/android";

        /// <summary>Ordem de execução entre os pós-processadores do Gradle (qualquer valor serve).</summary>
        public int callbackOrder => 100;

        /// <summary>Chamado pelo Unity depois de gerar o projeto Gradle; <paramref name="path"/> é a pasta do módulo unityLibrary.</summary>
        /// <param name="path">Pasta do módulo gerado.</param>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");

            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning($"[Sovereign] AndroidManifest.xml não encontrado em {manifestPath}; a permissão de instalar não foi adicionada.");
                return;
            }

            var document = new XmlDocument();
            document.Load(manifestPath);
            XmlElement root = document.DocumentElement;

            foreach (XmlNode node in root.ChildNodes)
            {
                if (node is XmlElement element && element.Name == "uses-permission" && element.GetAttribute("name", AndroidNamespace) == Permission)
                {
                    return; // já existe
                }
            }

            XmlElement permission = document.CreateElement("uses-permission");
            permission.SetAttribute("name", AndroidNamespace, Permission);
            root.InsertBefore(permission, root.FirstChild);
            document.Save(manifestPath);
            Debug.Log($"[Sovereign] Permissão {Permission} adicionada ao AndroidManifest do módulo unityLibrary.");
        }
    }
}
