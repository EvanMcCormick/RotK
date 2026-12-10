using System.IO;

namespace RotK.Engine.Tests
{
    public static class RepoPaths
    {
        public static string Root
        {
            get
            {
                var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
                while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "data")))
                    dir = dir.Parent;
                return dir?.FullName ?? throw new DirectoryNotFoundException("Could not find repo root (folder containing data/).");
            }
        }

        public static string Data(params string[] parts) => Path.Combine(Root, Path.Combine("data", Path.Combine(parts)));
    }
}
