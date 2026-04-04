using System;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Collections.Generic;

class Program {
    static void Main() {
        var dllPath = @"c:\Program Files (x86)\Steam\steamapps\common\LongYinLiZhiZhuan\MelonLoader\Il2CppAssemblies\Assembly-CSharp.dll";
        using var fs = new FileStream(dllPath, FileMode.Open, FileAccess.Read);
        using var peReader = new PEReader(fs);
        var meta = peReader.GetMetadataReader();
        var types = meta.TypeDefinitions;
        var outLines = new List<string>();

        foreach (var handle in types) {
            var typeDef = meta.GetTypeDefinition(handle);
            var name = meta.GetString(typeDef.Name);

            if (name == "KungfuSkillLvData" || name == "PracticeExpData") {
                outLines.Add("Class: " + name);
                foreach (var f in typeDef.GetFields()) {
                    outLines.Add("  Field: " + meta.GetString(meta.GetFieldDefinition(f).Name));
                }
                outLines.Add("");
            }
        }
        File.WriteAllLines(@"c:\Program Files (x86)\Steam\steamapps\common\LongYinLiZhiZhuan\ModDev\exp_data_info.txt", outLines);
    }
}
