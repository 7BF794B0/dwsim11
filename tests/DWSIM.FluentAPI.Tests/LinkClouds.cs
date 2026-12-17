using System;
using System.Reflection;
using DWSIM.Extensions.SolidCraft.Viewer3D;

namespace DWSIM.FluentAPI.Tests
{
    /// <summary>
    /// Lets the point cloud tests close the caches that a <see cref="FlowsheetLink"/> keeps open. The
    /// measuring of a link opens the points.bin of each cloud it reads and keeps it open, and the link
    /// closes those files when it stops. The tests use links that were never started, so Dispose
    /// returns before it reaches the caches, and the temporary folder of the test could not be deleted.
    /// </summary>
    static class LinkClouds
    {
        /// <summary>Disposes the link, and then closes its cloud caches and waits for the measuring that still reads them.</summary>
        public static void Close(FlowsheetLink link)
        {
            if (link == null) return;
            link.Dispose();
            var close = typeof(FlowsheetLink).GetMethod("CloseClouds", BindingFlags.Instance | BindingFlags.NonPublic);
            if (close == null) throw new MissingMethodException(nameof(FlowsheetLink), "CloseClouds");
            close.Invoke(link, new object[] { null });
        }
    }
}
