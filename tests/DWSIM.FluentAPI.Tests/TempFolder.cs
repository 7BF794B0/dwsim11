using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;

namespace DWSIM.FluentAPI.Tests
{
    /// <summary>
    /// Deletes the folders that the tests make in the temporary folder, and writes to the test output
    /// when one of them stays behind, so that a file left open by a test does not go unnoticed.
    /// </summary>
    static class TempFolder
    {
        /// <summary>Deletes the folder and everything in it. If the delete fails, the test output names the folder and the files that are still open.</summary>
        public static void Delete(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
            try { Directory.Delete(folder, true); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                var open = Open(folder);
                TestContext.Progress.WriteLine("The temporary folder " + folder + " was not deleted: " + e.Message
                    + (open.Count == 0 ? "" : " Files still open: " + string.Join(", ", open)));
            }
        }

        /// <summary>The files under the folder that another handle still holds open.</summary>
        static List<string> Open(string folder)
        {
            var open = new List<string>();
            if (!Directory.Exists(folder)) return open;
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                if (!CanOpenAlone(file)) open.Add(file.Substring(folder.Length).TrimStart(Path.DirectorySeparatorChar));
            return open;
        }

        static bool CanOpenAlone(string file)
        {
            try { using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None)) return true; }
            catch (FileNotFoundException) { return true; }
            catch (DirectoryNotFoundException) { return true; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
