using System.IO;
using UnityEngine;
using Sirenix.Serialization;

namespace Core.Runtime.Utilities
{
    public sealed class FileStorageProvider : IStorageProvider
    {
        readonly string basePath;

        public FileStorageProvider(string subFolder = null)
        {
            basePath = string.IsNullOrEmpty(subFolder)
                ? Application.persistentDataPath
                : Path.Combine(Application.persistentDataPath, subFolder);

            if (!Directory.Exists(basePath))
                Directory.CreateDirectory(basePath);
        }

        string PathFor(string fileName) => Path.Combine(basePath, $"{fileName}.dat");

        public GlobalSave Load(string fileName)
        {
            var path = PathFor(fileName);
            if (!File.Exists(path)) return null;

            var bytes = File.ReadAllBytes(path);
            return SerializationUtility.DeserializeValue<GlobalSave>(bytes, DataFormat.Binary);
        }

        public void Save(GlobalSave save, string fileName)
        {
            var path = PathFor(fileName);
            var bytes = SerializationUtility.SerializeValue(save, DataFormat.Binary);
            File.WriteAllBytes(path, bytes);
        }

        public void Delete(string fileName)
        {
            var path = PathFor(fileName);
            if (File.Exists(path)) File.Delete(path);
        }

        public bool UseThreads() => true; 
    }
}