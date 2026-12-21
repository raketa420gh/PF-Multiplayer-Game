"""Runs NewWeaponMeshes outside Unity: compiles it with the project's WeaponMesh / WeaponParts (patched to write OBJ instead of
baking assets) against UnityStub.cs using the .NET SDK bundled with the Editor, writes <out>/<Weapon>.obj (+ .mtl names).
  py run.py <outDir> [Weapon ...]   (no names = every weapon)
Then: blender --background --factory-startup --python render.py -- <outDir>"""
import os, re, sys, glob, json, subprocess
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "../../../.."))
SDK = "C:/Program Files/Unity/Hub/Editor/6000.5.0f1/Editor/Data/DotNetSdk"
OUT = os.path.abspath(sys.argv[1]); BUILD = os.path.join(OUT, "build"); os.makedirs(BUILD, exist_ok=True)
battle = os.path.join(ROOT, "Assets/Game/Scripts/Editor/Battle")

mesh = open(os.path.join(battle, "WeaponMesh.cs"), encoding="utf-8").read()
mesh = mesh.replace("using UnityEditor;\n", "").replace('public const string Folder = BattleEditorUtility.ModelsFolder + "/Weapons";', "")
mesh = re.sub(r"        /// Bakes the parts.*?(?=        private static Vector3 FacePoint)", "", mesh, flags=re.S)
mesh = re.sub(r"        private Mesh Bake.*?(?=        private static Vector3Int Quantize)", "", mesh, flags=re.S)
obj = '''
        public void WriteObj(string path)
        {
            var w = new System.Text.StringBuilder();
            w.AppendLine("mtllib none");
            for (int i = 0; i < _positions.Count; i++) w.AppendLine(System.FormattableString.Invariant($"v {-_positions[i].x} {_positions[i].z} {_positions[i].y}"));
            for (int m = 0; m < _materials.Count; m++)
            {
                w.AppendLine("usemtl " + _materials[m].name);
                for (int t = 0; t < _triangleMaterials.Count; t++)
                    if (_triangleMaterials[t] == m) w.AppendLine($"f {t * 3 + 1} {t * 3 + 2} {t * 3 + 3}");
            }
            System.IO.File.WriteAllText(path, w.ToString());
        }
'''
mesh = mesh[:mesh.rstrip().rstrip("}").rstrip().rstrip("}").rfind("}") + 1] + obj + "    }\n}\n"
open(os.path.join(BUILD, "WeaponMesh.cs"), "w", encoding="utf-8").write(mesh)
open(os.path.join(BUILD, "Program.cs"), "w", encoding="utf-8").write('''
using System.Collections.Generic;
using UnityEngine;
namespace Game.Scripts.Editor.Battle
{
    internal static class WeaponMaterials
    {
        private static readonly Dictionary<string, Material> s_all = new();
        private static Material Get(string n) => s_all.TryGetValue(n, out Material m) ? m : s_all[n] = new Material(n);
        public static Material Steel => Get("Steel"); public static Material Iron => Get("Iron"); public static Material Brass => Get("Brass");
        public static Material Wood => Get("Wood"); public static Material DarkWood => Get("DarkWood"); public static Material Leather => Get("Leather");
        public static Material DarkLeather => Get("DarkLeather"); public static Material Horn => Get("Horn"); public static Material Yew => Get("Yew"); public static Material Hide => Get("Hide");
        public static Material Crystal => Get("Crystal");
    }
}
namespace Preview
{
    internal static class Program
    {
        private static void Main(string[] args)
        {
            // Every public static NewWeaponMeshes method taking a WeaponMesh is a weapon (args[1..] picks some by name).
            var all = new System.Collections.Generic.List<(string, System.Action<Game.Scripts.Editor.Battle.WeaponMesh>)>();
            foreach (var m in typeof(Game.Scripts.Editor.Dungeon.NewWeaponMeshes).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                if (m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(Game.Scripts.Editor.Battle.WeaponMesh) && (args.Length < 2 || System.Array.IndexOf(args, m.Name) > 0))
                    all.Add((m.Name, (System.Action<Game.Scripts.Editor.Battle.WeaponMesh>)m.CreateDelegate(typeof(System.Action<Game.Scripts.Editor.Battle.WeaponMesh>))));
            foreach (var (name, build) in all)
            {
                var mesh = new Game.Scripts.Editor.Battle.WeaponMesh();
                build(mesh);
                mesh.WriteObj(System.IO.Path.Combine(args[0], name + ".obj"));
            }
        }
    }
}
''')
refs = glob.glob(f"{SDK}/packs/Microsoft.NETCore.App.Ref/*/ref/net8.0/*.dll")
srcs = [os.path.join(HERE, "UnityStub.cs"), os.path.join(BUILD, "WeaponMesh.cs"), os.path.join(battle, "WeaponParts.cs"),
        os.path.join(BUILD, "Program.cs"), os.path.join(HERE, "../NewWeaponMeshes.cs.txt")]
exe = os.path.join(BUILD, "preview.dll")
rsp = os.path.join(BUILD, "build.rsp")
open(rsp, "w").write("\n".join(["-nologo", "-noconfig", "-nostdlib+", "-target:exe", "-langversion:latest", "-nowarn:CS0660,CS0661", f'-out:"{exe}"']
                               + [f'-r:"{r}"' for r in refs] + [f'"{s}"' for s in srcs]))
csc = glob.glob(f"{SDK}/sdk/*/Roslyn/bincore/csc.dll")[0]
r = subprocess.run([f"{SDK}/dotnet.exe", csc, f"@{rsp}"], capture_output=True, text=True); print(r.stdout, r.stderr)
if r.returncode: sys.exit(r.returncode)
ver = os.path.basename(glob.glob(f"{SDK}/shared/Microsoft.NETCore.App/*")[0])
json.dump({"runtimeOptions": {"tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": ver}}}, open(os.path.join(BUILD, "preview.runtimeconfig.json"), "w"))
r = subprocess.run([f"{SDK}/dotnet.exe", exe, OUT] + sys.argv[2:], capture_output=True, text=True); print(r.stdout, r.stderr); sys.exit(r.returncode)
