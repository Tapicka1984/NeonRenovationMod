using System.IO;

namespace NeonRenovationMod
{
    internal static class SpritePack
    {
        private const string FileName = "sprites.pack";

        public static int Unpack(string folder)
        {
            string pack = Path.Combine(folder, FileName);
            if (!File.Exists(pack)) return 0;
            string root = Path.GetFullPath(Path.Combine(folder, "sprites")) + Path.DirectorySeparatorChar;
            int count;
            using (var reader = new BinaryReader(File.OpenRead(pack)))
            {
                count = reader.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    string name = reader.ReadString();
                    int length = reader.ReadInt32();
                    byte[] data = reader.ReadBytes(length);
                    if (data.Length != length) throw new EndOfStreamException(FileName + " is not complete");
                    string target = Path.GetFullPath(Path.Combine(root, name.Replace('/', Path.DirectorySeparatorChar)));
                    if (!target.StartsWith(root)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.WriteAllBytes(target, data);
                }
            }
            File.Delete(pack);
            return count;
        }
    }
}
