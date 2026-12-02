using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace ChatGPTPrologue
{
    [DataContract]
    public sealed class LaunchTarget
    {
        [DataMember(IsRequired = true)] public string FileName;
        [DataMember(IsRequired = true)] public string Arguments;
        [DataMember(IsRequired = true)] public string WorkingDirectory;
    }

    [DataContract]
    public sealed class ShortcutBackup
    {
        [DataMember(IsRequired = true)] public string LinkPath;
        [DataMember(IsRequired = true)] public string BackupName;
        [DataMember(IsRequired = true)] public bool Created;
        [DataMember(IsRequired = true)] public string Icon;
    }

    [DataContract]
    public sealed class InstallState
    {
        [DataMember(IsRequired = true)] public int Version;
        [DataMember(IsRequired = true)] public LaunchTarget Target;
        [DataMember(IsRequired = true)] public List<ShortcutBackup> Entries;
    }

    public static class Configuration
    {
        public static T Read<T>(string file)
        {
            using (var stream = File.OpenRead(file))
            {
                object result = new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
                if (result == null) throw new InvalidDataException("配置为空：" + file);
                return (T)result;
            }
        }

        public static void Write<T>(string file, T value)
        {
            using (var stream = File.Create(file)) new DataContractJsonSerializer(typeof(T)).WriteObject(stream, value);
        }
    }
}
