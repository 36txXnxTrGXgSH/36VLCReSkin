using System.Reflection;
// Les DLL systeme ne sont cherchees que dans System32, jamais a cote de l'exe ni de la video ouverte.
[assembly: System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]
[assembly: AssemblyTitle("36VLCReSkin")]
[assembly: AssemblyProduct("36VLCReSkin")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyDescription("Interface légère pour le moteur de VLC (projet indépendant de VideoLAN)")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
