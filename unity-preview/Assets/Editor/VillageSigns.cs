using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WindyIslands.Preview
{
    public static partial class BuildPreview
    {
        // Label order matches the four-column wayfinding atlas, from the top left.
        static readonly string[] SignLabels = {
            "На вершину","Пёстрый рынок","Смотровой холм","Яблоневые террасы","К деревне","К площади",
            "Площадь","Вишнёвый сад","Мельница","Маяк","Сад фонарей →","← К деревне",
            "← Сад фонарей","К деревне →","Грот Эха","Верфь облаков","Сад Шлюзов",
            "Туманная звонница","Камышовая заводь","Деревенская почта"
        };
        static void LetterSign(Transform parent, string label, Vector3 center, Quaternion rotation,
            float width, float height)
        {
            const float depth = .144f;
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Основа вывески";
            board.transform.SetParent(parent,true);
            board.transform.SetPositionAndRotation(center,rotation);
            board.transform.localScale = new Vector3(width + .035f,height + .035f,depth*2-.006f);
            var edge = AssetDatabase.LoadAssetAtPath<Material>(generated + "/Sign frame.mat");
            if (!edge)
            {
                edge = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                edge.SetColor("_BaseColor",new Color32(74,55,39,255));
                edge = SaveAsset(edge,"Sign frame.mat");
            }
            board.GetComponent<MeshRenderer>().sharedMaterial = edge;
            PaintFace(label, center + rotation * Vector3.back * depth, rotation);
            string reverse = label == "Сад фонарей →" ? "← Сад фонарей" :
                label == "← К деревне" ? "К деревне →" : label;
            PaintFace(reverse, center + rotation * Vector3.forward * depth, rotation * Quaternion.Euler(0,180,0));

            void PaintFace(string caption, Vector3 position, Quaternion face)
            {
                int tile = Array.IndexOf(SignLabels,caption);
                if (tile < 0) throw new ArgumentException("Missing sign artwork for " + caption);
                var plate = GameObject.CreatePrimitive(PrimitiveType.Quad);
                plate.name = "Вывеска · " + caption;
                UnityEngine.Object.DestroyImmediate(plate.GetComponent<Collider>());
                plate.transform.SetParent(parent,true);
                plate.transform.SetPositionAndRotation(position,face);
                plate.transform.localScale = new Vector3(width,height,1);
                string path = $"Lettered sign {tile}.mat";
                Material ink = AssetDatabase.LoadAssetAtPath<Material>(generated + "/" + path);
                if (!ink)
                {
                    ink = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AdventureBranding/wayfinding.png");
                    if (!atlas) throw new InvalidOperationException("Missing wayfinding atlas");
                    ink.SetTexture("_BaseMap",atlas);
                    ink.SetTextureScale("_BaseMap",new Vector2(.25f,.125f));
                    ink.SetTextureOffset("_BaseMap",new Vector2(tile%4*.25f,1-(tile/4+1)*.125f));
                    ink = SaveAsset(ink,path);
                }
                var renderer = plate.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = ink;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
