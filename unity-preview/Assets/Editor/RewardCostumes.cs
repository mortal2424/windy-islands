using System;
using System.Collections.Generic;
using UnityEngine;

namespace WindyIslands.Preview
{
    public static partial class BuildPreview
    {
        static Transform[] BuildHarvestApples()
        {
            var positions = new[] { new Vector2(.4f,-27.5f), new Vector2(-1.3f,-30),
                new Vector2(1.4f,-32.5f), new Vector2(0,-35), new Vector2(2.1f,-37.2f) };
            var red = ChapterMaterial("apple skin", new Color32(211,59,41,255));
            var green = ChapterMaterial("apple leaf", new Color32(103,150,64,255));
            var stem = ChapterMaterial("apple stalk", new Color32(105,69,47,255));
            var apples = new Transform[positions.Length];
            var orchard = new GameObject("Урожай на террасах").transform;
            for (int i = 0; i < apples.Length; i++)
            {
                Vector2 p = positions[i];
                if (!Physics.Raycast(new Vector3(p.x,1.6f,p.y), Vector3.down, out var floor, 3f, 1)
                    || floor.normal.y < .65f) throw new InvalidOperationException("Unreachable apple " + i);
                var fruit = new GameObject("Apple " + i).transform;
                fruit.SetParent(orchard,false);
                fruit.position = floor.point + Vector3.up * .48f;
                WindShape(fruit,"Яблоко",PrimitiveType.Sphere,Vector3.zero,new Vector3(.38f,.34f,.37f),red);
                WindShape(fruit,"Черенок",PrimitiveType.Cylinder,new Vector3(0,.18f,0),new Vector3(.025f,.055f,.025f),stem);
                WindShape(fruit,"Лист",PrimitiveType.Sphere,new Vector3(.068f,.20f,0),new Vector3(.14f,.034f,.07f),green)
                    .localRotation = Quaternion.Euler(0,0,18);
                apples[i] = fruit;
            }
            return apples;
        }

        static partial class CoverOutfits
        {
            // Below the armpits the forelegs and belly overlap in X and Y, but belong to
            // separate mesh islands. Walk from each paw up to the armpit across welded UV seams.
            static bool[] CapybaraLowerArms(Mesh mesh)
            {
                var vertices = mesh.vertices;
                var faces = mesh.triangles;
                var neighbors = new Dictionary<Vector3, List<int>>();
                var pending = new Queue<Vector3>();
                var visited = new HashSet<Vector3>();
                var arm = new bool[vertices.Length];
                for (int i = 0; i < faces.Length; i++)
                {
                    int from = faces[i], to = faces[i - i % 3 + (i + 1) % 3];
                    Vector3 p = vertices[from];
                    if (p.y >= .735f || vertices[to].y >= .735f) continue;
                    if (!neighbors.TryGetValue(p, out var edges))
                        neighbors[p] = edges = new List<int>();
                    edges.Add(to);
                    if (!neighbors.TryGetValue(vertices[to], out var reverse))
                        neighbors[vertices[to]] = reverse = new List<int>();
                    reverse.Add(from);
                    if (p.y < .50f && p.y > .38f && Mathf.Abs(p.x) > .40f && visited.Add(p))
                        pending.Enqueue(p);
                }
                while (pending.Count > 0)
                {
                    var p = pending.Dequeue();
                    if (!neighbors.TryGetValue(p, out var edges)) continue;
                    foreach (int index in edges)
                    {
                        if (visited.Add(vertices[index])) pending.Enqueue(vertices[index]);
                    }
                }
                for (int i = 0; i < vertices.Length; i++) arm[i] = visited.Contains(vertices[i]);
                return arm;
            }

            public static Transform[] BuildRewards(Transform[] actors)
            {
                var roots = new Transform[6];
                var colors = new[] { new Color32(36,59,85,255), new Color32(48,51,93,255),
                    new Color32(141,54,66,255), new Color32(118,149,119,255),
                    new Color32(222,208,171,255), new Color32(64,100,134,255) };
                var brass = Fabric("reward-brass",new Color32(202,149,77,255),.48f,.48f);
                var ivory = Fabric("reward-cream",new Color32(239,222,185,255),grain:WovenGrain);
                var leather = Fabric("reward-hide",new Color32(122,77,51,255),grain:LeatherGrain);
                var leaf = Fabric("reward-leaf",new Color32(96,142,87,255));
                var red = Fabric("reward-berry",new Color32(179,60,54,255));
                var amber = Fabric("reward-amber",new Color32(255,177,56,255),smoothness:.65f);
                var silver = Fabric("reward-silver",new Color32(210,216,219,255),.35f,.45f);
                var lowerArms = CapybaraLowerArms(actors[1].GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh);
                for (int i = 0; i < roots.Length; i++)
                {
                    bool cap = i % 2 == 1;
                    Transform actor = actors[i % 2];
                    var root = Child(actor,"Quest costume " + i);
                    roots[i] = root;
                    var rig = actor.GetComponent<UprightAnimal>();
                    var chest = Anchor(root,rig.TorsoJoint,"Chest details");
                    var head = Anchor(root,rig.HeadJoint,"Headwear");
                    BodySurface skin = BoundSurface(actor);
                    float h = 0;
                    foreach (var point in skin.Points) h = Mathf.Max(h,point.y);
                    float collar = cap ? .687f : .738f;
                    float waist = cap ? .294f : .327f;
                    var cloth = Fabric("reward-cloth-" + i, colors[i], grain: WovenGrain, repeats: 4);
                    float Cut(Vector3 p)
                    {
                        float y = p.y / h, x = Mathf.Abs(p.x) / h;
                        float shoulder = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.07f, .20f, x));
                        float neckline = collar + .038f * shoulder;
                        if (i == 5)
                        {
                            float front = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.07f, .07f, p.z / h));
                            float panelTop = Mathf.Lerp(.565f, .605f, front);
                            float bib = Mathf.Min(panelTop - y, .195f - x);

                            // Trace the same band on the front and back of the skinned body.
                            // As it rises it curves outward until both faces meet over the shoulder.
                            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(panelTop - .025f, .728f, y));
                            float fastening = Mathf.Lerp(.14f, .091f, front);
                            float center = Mathf.Lerp(fastening, .229f, rise);
                            float band = Mathf.Min(.034f - Mathf.Abs(x - center), y - (panelTop - .035f));
                            float denim = Mathf.Max(.445f - y, Mathf.Max(bib, band));
                            return h * Mathf.Min(y - .132f, denim);
                        }
                        if (cap)
                        {
                            float frontDip = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.015f, .13f, p.z / h))
                                * Mathf.Clamp01(1 - x / .14f) * (i == 3 ? .05f : .023f);
                            return h * Mathf.Min(y - waist, neckline - frontDip - y);
                        }
                        // Follow the rounded back up to the neck. Reserve a tail opening only at the hem.
                        float back = Mathf.Lerp(-.145f, -.28f, Mathf.InverseLerp(.33f, .47f, y));
                        return h * Mathf.Min(y - waist, neckline - y, p.z / h - back);
                    }
                    float Cuff(int index)
                    {
                        if (cap && lowerArms[index])
                            return i == 5 ? -h : skin.Points[index].y - .49f * h;
                        return float.PositiveInfinity;
                    }
                    AddClippedGarment(actor, root, skin.Points, Cut, .009f, "Fitted cloth",
                        "Reward cloth " + i + ".asset", cloth, Cuff);

                    Vector3 Front(float x,float y,float lift=.015f) =>
                        new Vector3(x*h,y*h,skin.Front(x*h,y*h,cap ? .18f : .26f)+lift);
                    void Detail(string name, PrimitiveType shape, Vector3 center, Vector3 size, Material mat, float tilt=0) =>
                        Solid(root,chest,name,shape,center,size*h,Quaternion.Euler(0,0,tilt),mat);
                    void Button(float x,float y, Material mat) => Detail("Button",PrimitiveType.Sphere,Front(x,y),
                        new Vector3(.027f,.027f,.013f),mat);
                    void Head(string name, PrimitiveType shape, float y, float z, Vector3 size, Material mat, float x=0) =>
                        Solid(root,head,name,shape,new Vector3(x*h,y*h,z),size*h,Quaternion.identity,mat);
                    float crownZ = Slice(skin.Points,h*.91f,h*.975f,h*.22f).center.z;
                    void Hat(Material felt, bool brim)
                    {
                        Head("Crown",PrimitiveType.Sphere,.966f,crownZ,new Vector3(.265f,.135f,.238f),felt);
                        Head("Hat band",PrimitiveType.Cylinder,.952f,crownZ,new Vector3(.269f,.019f,.244f),brim?leather:felt);
                    }
                    if (i == 0)
                    {
                        Hat(cloth,false);
                        foreach (float y in new[]{.45f,.535f,.618f}) { Button(-.048f,y,brass); Button(.048f,y,brass); }
                        Vector3 lamp = Front(-.115f,.39f,.035f);
                        Detail("Lantern glass",PrimitiveType.Cylinder,lamp,new Vector3(.064f,.039f,.063f),amber);
                        foreach (int sign in new[]{-1,1})
                            Detail("Lantern brass rim",PrimitiveType.Cylinder,lamp+Vector3.up*(sign*.046f*h),
                                new Vector3(.075f,.009f,.075f),brass);
                        for (int k=0;k<4;k++)
                        {
                            float a=k*Mathf.PI*.5f;
                            Detail("Lantern frame",PrimitiveType.Cylinder,lamp+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.031f*h,
                                new Vector3(.008f,.046f,.008f),brass);
                        }
                    }
                    else if (i == 1)
                    {
                        var seam = Fabric("reward-quilt-thread",new Color32(88,91,127,255));
                        foreach(int direction in new[]{-1,1})
                        for(int row=0;row<3;row++)
                        {
                            var path=new Vector2[10];
                            for(int j=0;j<path.Length;j++)
                            {
                                float x=Mathf.Lerp(-.137f,.137f,j/9f);
                                path[j]=new Vector2(x,.393f+.068f*row+direction*.31f*x)*h;
                            }
                            AddMesh(root,chest,"Quilt stitching",FrontRibbon(skin,path,.0035f,.020f,.19f),seam);
                        }
                        var stars = new[]{new Vector2(-.10f,.53f),new Vector2(-.07f,.58f),new Vector2(.015f,.56f),
                            new Vector2(.072f,.60f),new Vector2(.105f,.57f),new Vector2(.055f,.535f),new Vector2(-.10f,.53f)};
                        Vector3 prior = Vector3.zero;
                        for(int k=0;k<stars.Length;k++)
                        {
                            var s = stars[k]*h;
                            Vector3 pos=skin.Project(new Vector3(s.x,s.y,-2),Vector3.forward,.021f,new Vector3(s.x,s.y,-.18f));
                            Detail("Constellation star",PrimitiveType.Sphere,pos,Vector3.one*.015f,silver);
                            if(k>0) Solid(root,chest,"Silver thread",PrimitiveType.Cylinder,(pos+prior)*.5f,
                                new Vector3(.005f,(pos-prior).magnitude*.5f,.005f),Quaternion.FromToRotation(Vector3.up,pos-prior),silver);
                            prior=pos;
                        }
                        Detail("Rolled chart",PrimitiveType.Cylinder,Front(.107f,.46f,.026f),new Vector3(.041f,.064f,.041f),ivory,-16);
                        Detail("Map pocket",PrimitiveType.Cube,Front(.108f,.43f,.033f),new Vector3(.095f,.075f,.025f),cloth);
                    }
                    else if (i == 2)
                    {
                        var neck = Slice(skin.Points,.65f*h,.70f*h,.18f*h);
                        AddMesh(root,chest,"Cream neckerchief",Band(skin,neck.center.z,
                            t=>h*(.68f-.055f*t),t=>h*(.72f-.035f*t),.017f),ivory);
                        Vector3 at=Front(-.12f,.425f,.035f);
                        LeatherPouch(root,chest,"Dispatch satchel",at,new Vector3(.18f,.13f,.06f)*h,Quaternion.identity,leather);
                        Detail("Letter",PrimitiveType.Cube,at+new Vector3(.01f,.057f,.025f)*h,new Vector3(.127f,.068f,.009f),ivory,8);
                        Detail("Postage stamp",PrimitiveType.Cube,at+new Vector3(.051f,.083f,.032f)*h,new Vector3(.023f,.02f,.008f),red,8);
                    }
                    else if (i == 3)
                    {
                        Hat(cloth,false);
                        Head("Cap visor",PrimitiveType.Sphere,.945f,crownZ+.096f*h,new Vector3(.244f,.021f,.166f),leather);
                        foreach(float y in new[]{.39f,.465f,.54f}) Button(0,y,leather);
                        Detail("Pencil",PrimitiveType.Cylinder,Front(.083f,.535f,.025f),new Vector3(.012f,.052f,.012f),amber,-10);
                        Detail("Pocket",PrimitiveType.Cube,Front(.086f,.49f,.029f),new Vector3(.081f,.062f,.018f),cloth);
                        Detail("Paw seal",PrimitiveType.Sphere,Front(.086f,.49f,.045f),Vector3.one*.025f,brass);
                        for(int k=-1;k<=1;k++) Detail("Paw toe",PrimitiveType.Sphere,Front(.086f+k*.012f,.505f,.044f),Vector3.one*.011f,brass);
                    }
                    else if(i == 4)
                    {
                        Hat(amber,true);
                        Head("Straw brim",PrimitiveType.Cylinder,.936f,crownZ,new Vector3(.38f,.009f,.34f),amber);
                        for(int k=0;k<3;k++)
                            Head("Rolled veil",PrimitiveType.Cylinder,.95f+k*.009f,crownZ,new Vector3(.284f,.003f,.254f),ivory);
                        Vector3 bee=Front(.093f,.625f);
                        Detail("Bee",PrimitiveType.Sphere,bee,new Vector3(.044f,.027f,.02f),amber,20);
                        Detail("Bee stripes",PrimitiveType.Sphere,bee+Vector3.forward*.005f,new Vector3(.013f,.028f,.02f),leather,20);
                        for(int k=-1;k<=1;k+=2) Detail("Bee wing",PrimitiveType.Sphere,bee+new Vector3(.014f*k,.017f,.006f)*h,new Vector3(.022f,.029f,.01f),ivory,30*k);
                    }
                    else
                    {
                        Head("Kerchief",PrimitiveType.Sphere,.95f,crownZ,new Vector3(.29f,.100f,.255f),red);
                        Head("Kerchief knot",PrimitiveType.Sphere,.94f,crownZ-.105f*h,new Vector3(.074f,.052f,.071f),red);
                        for(int k=-2;k<=2;k++) Head("Apple print",PrimitiveType.Sphere,.964f,crownZ+(.10f-.012f*Mathf.Abs(k))*h,
                            Vector3.one*.017f,ivory,.047f*k);
                        Button(-.091f,.585f,brass); Button(.091f,.585f,brass);
                        Detail("Carrot",PrimitiveType.Sphere,Front(.03f,.51f,.028f),new Vector3(.037f,.083f,.031f),amber,-14);
                        Detail("Carrot tops",PrimitiveType.Sphere,Front(.041f,.554f,.025f),new Vector3(.035f,.052f,.023f),leaf,-19);
                        Detail("Bib pocket",PrimitiveType.Cube,Front(.014f,.471f,.039f),new Vector3(.139f,.086f,.027f),cloth);
                        Detail("Leaf patch",PrimitiveType.Sphere,Front(-.104f,.23f),new Vector3(.055f,.082f,.012f),leaf,-26);
                    }
                    root.gameObject.SetActive(false);
                }
                return roots;
            }
        }
    }
}
