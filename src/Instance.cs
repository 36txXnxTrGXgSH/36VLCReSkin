// Une seule fenetre : Windows lance un programme par video selectionnee. Le premier garde la main,
// les suivants lui passent leur fichier et se ferment sans rien afficher.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace ReSkin36
{
    public static class Instance
    {
        [DllImport("user32")] static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("kernel32")] static extern bool GetNamedPipeServerProcessId(IntPtr tube, out int pid);
        const int Limite = 1 << 20; // caracteres par envoi

        static Mutex verrou; static volatile bool ferme; static string nom;
        static readonly List<string> recus = new List<string>();
        public static event Action Recu; // appele hors du fil de l'interface

        // Vrai si une autre fenetre a pris les fichiers : il n'y a plus qu'a quitter.
        public static bool Transmettre(string[] args)
        {
            try
            {
                nom = "36VLCReSkin-" + Process.GetCurrentProcess().SessionId + "-" + WindowsIdentity.GetCurrent().User.Value;
                string[] fichiers = args.Select(Complet).ToArray();
                verrou = new Mutex(false, @"Local\" + nom);
                for (var t = Stopwatch.StartNew(); t.ElapsedMilliseconds < 8000; Thread.Sleep(60))
                {
                    bool premier; try { premier = verrou.WaitOne(0); } catch (AbandonedMutexException) { premier = true; }
                    if (premier) { var f = new Thread(Ecouter) { IsBackground = true }; f.Start(); return false; }
                    if (fichiers.Length == 0) break; // lance sans video : fenetre independante
                    if (Envoyer(fichiers)) return true;
                }
            }
            catch (Exception) { }
            verrou = null; return false; // dans le doute, ouvrir quand meme la video
        }
        static string Complet(string a) { try { return a.Contains("://") ? a : Path.GetFullPath(a); } catch (Exception) { return a; } }

        static bool Envoyer(string[] fichiers)
        {
            try
            {
                using (var c = new NamedPipeClientStream(".", nom, PipeDirection.InOut))
                {
                    c.Connect(3000);
                    int pid; if (GetNamedPipeServerProcessId(c.SafePipeHandle.DangerousGetHandle(), out pid)) AllowSetForegroundWindow(pid);
                    var w = new BinaryWriter(c, Encoding.UTF8); w.Write(string.Join("\n", fichiers)); w.Flush();
                    return c.ReadByte() == 1;
                }
            }
            catch (Exception) { return false; }
        }

        static void Ecouter()
        {
            // Reserve a l'utilisateur en cours, et ferme au reseau.
            var droits = new PipeSecurity();
            droits.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
            droits.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
            while (!ferme)
            {
                try
                {
                    using (var s = new NamedPipeServerStream(nom, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, droits))
                    {
                        s.WaitForConnection();
                        string t = new BinaryReader(s, Encoding.UTF8).ReadString();
                        bool pris = !ferme && t.Length < Limite;
                        if (pris) lock (recus) recus.AddRange(t.Split('\n'));
                        s.WriteByte((byte)(pris ? 1 : 0)); s.WaitForPipeDrain();
                    }
                    var r = Recu; if (r != null && !ferme) r();
                }
                catch (Exception) { Thread.Sleep(20); }
            }
        }
        public static List<string> Prendre() { lock (recus) { var l = recus.ToList(); recus.Clear(); return l; } }
        // La fenetre se ferme : la prochaine video ouvrira la sienne. (Meme fil que Transmettre.)
        public static void Fermer() { ferme = true; if (verrou != null) try { verrou.ReleaseMutex(); } catch (Exception) { } verrou = null; }
    }
}
