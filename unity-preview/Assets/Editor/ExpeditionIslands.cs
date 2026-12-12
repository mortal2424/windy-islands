using UnityEngine;

namespace WindyIslands.Preview
{
    public static partial class BuildPreview
    {
        static partial class VillageLiving
        {
            sealed partial class VillageBuilder
            {
                public readonly Transform[] Ducklings = new Transform[2];
                public readonly Transform[] Channels = new Transform[3];
                static void Solid(Transform parent, Vector3 center, Vector3 size)
                {
                    var collider = parent.gameObject.AddComponent<BoxCollider>();
                    collider.center = center;
                    collider.size = size;
                }
                public void BuildExpeditions()
                {
                    Material[] soils = { stone, wood, grass, paving, grass };
                    for (int id = 0; id < soils.Length; id++)
                    {
                        var island = Child(root, VillageAdventure.IslandNames[id]);
                        island.position = VillageAdventure.IslandCenter(id);
                        TextSign(island.position + new Vector3(-2.1f,1.2f,-6),VillageAdventure.IslandNames[id],-12);
                        Box(island, Vector3.down * .65f, new Vector3(17,1.3f,22), soils[id]);
                        Solid(island, Vector3.down * .65f, new Vector3(17,1.3f,22));
                        for (int i = 0; i < 8; i++)
                        {
                            int side = i % 2 == 0 ? -1 : 1;
                            var edge = new Vector3(side * 7.8f,-1.25f,-8 + (i/2)*5);
                            Ball(island, edge, new Vector3(2.4f,2.4f,4.8f), cliff);
                            var at = new Vector3(side * 6.4f, 0, edge.z);
                            if (id == 0)
                            {
                                Ball(island, at + Vector3.up * 1.15f, new Vector3(2,3.1f,1.8f), cliff);
                                Solid(island, at + Vector3.up, new Vector3(1.4f,2,1.2f));
                            }
                            if (id == 1)
                            {
                                Rod(island, at, at + Vector3.up * 3.2f, .09f, bark);
                                Box(island, at + new Vector3(-side * .46f,2.25f,0), new Vector3(.92f,1.4f,.05f), i%3==0 ? rust : cream);
                                Solid(island, at + Vector3.up * 1.55f, new Vector3(.16f,3.1f,.16f));
                            }
                            if (id == 2)
                            {
                                Box(island, at + Vector3.up * .1f,new Vector3(1.75f,.2f,3.2f), bark);
                                for (int j = 0; j < 6; j++) Flower(island,at + new Vector3((j%2-.5f)*.64f,.21f,j/2-.9f),petal,2f);
                            }
                            if (id == 3)
                            {
                                Rod(island,at,at+Vector3.up*3.4f,.34f,stone);
                                Ball(island,at+Vector3.up*3.55f,new Vector3(.95f,.32f,.95f),blue);
                                Solid(island,at+Vector3.up*1.7f,new Vector3(.52f,3.4f,.52f));
                            }
                            if (id == 4)
                            {
                                Ball(island,at,new Vector3(3.3f,.09f,4.3f),water);
                                for (int j=0;j<5;j++)
                                {
                                    Vector3 stem = at + new Vector3(.26f*j-.52f,0,.36f*Mathf.Sin(j*2));
                                    Rod(island,stem,stem+Vector3.up*.85f,.024f,leaves);
                                    Ball(island,stem+Vector3.up*.89f,new Vector3(.09f,.23f,.09f),bark);
                                }
                            }
                        }
                        for (int j = 0; j < 3; j++)
                        {
                            Vector3 at = VillageAdventure.Station(id,j) - island.position;
                            BuildStation(island,id,j,at);
                        }
                        Finish(island);
                    }
                }
                void BuildStation(Transform island, int id, int step, Vector3 at)
                {
                    switch (id)
                    {
                        case 0:
                            for (int j = -1; j <= 1; j++)
                                Box(island,at+Vector3.right*j*.34f,new Vector3(.35f,1.4f-.4f*Mathf.Abs(j),.42f),
                                    step==0 ? blue : step==1 ? teal : petal,Quaternion.Euler(0,35,-j*18));
                            Solid(island,at,new Vector3(.7f,1f,.42f));
                            break;
                        case 1:
                            for (int j = 0; j < 16; j++)
                            {
                                float a=j*Mathf.PI/8, b=(j+1)*Mathf.PI/8;
                                Rod(island, at+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*1.34f,
                                    at+new Vector3(Mathf.Cos(b),Mathf.Sin(b),0)*1.34f,.075f,golden);
                            }
                            break;
                        case 2:
                            Vector3 start = new Vector3(at.x, .045f, at.z);
                            Vector3 end = step == 2 ? new Vector3(-6,.045f,8) :
                                VillageAdventure.Station(2,step+1) - island.position;
                            end.y = start.y;
                            var channel = Child(island, "Оросительный канал");
                            channel.localPosition = (start+end)*.5f;
                            channel.localRotation = Quaternion.LookRotation(end-start);
                            float length = Vector3.Distance(start,end);
                            Box(channel, Vector3.zero, new Vector3(.58f,.06f,length), bark);
                            Finish(channel);
                            Channels[step] = Child(channel,"Вода");
                            Box(Channels[step], Vector3.up*.04f,new Vector3(.48f,.025f,length),water);
                            Finish(Channels[step]);
                            Box(island, at, new Vector3(1.6f,.95f,.72f),stone);
                            Solid(island,at,new Vector3(1.6f,.95f,.72f));
                            Box(island, at+Vector3.up*.5f,new Vector3(1.3f,.04f,.5f),water);
                            for (int j=0;j<4;j++)
                                Box(island,at+Vector3.back*.45f,new Vector3(.085f,.82f,.08f),teal,Quaternion.Euler(0,0,j*45));
                            break;
                        case 3:
                            for(int side=-1;side<=1;side+=2)
                            {
                                Vector3 foot = new Vector3(at.x+side*1.27f,0,at.z);
                                Rod(island,foot,foot+Vector3.up*2.8f,.11f,bark);
                                Solid(island,foot+Vector3.up*1.4f,new Vector3(.2f,2.8f,.2f));
                            }
                            Box(island,at+Vector3.up*1.05f,new Vector3(2.8f,.19f,.22f),wood);
                            Rod(island,at,at+Vector3.up*1.05f,.035f,black);
                            Ball(island,at,new Vector3(.55f,.53f,.55f)*(1+step*.16f),golden);
                            break;
                        case 4:
                            var bird = Child(island,step==2 ? "Утка" : "Утёнок");
                            bird.localPosition = new Vector3(at.x,0,at.z);
                            if(step<2) Ducklings[step]=bird;
                            else bird.localScale=Vector3.one*1.5f;
                            Ball(bird,Vector3.up*.24f,new Vector3(.48f,.36f,.61f),step==2 ? cream : golden);
                            Ball(bird,new Vector3(0,.47f,.2f),Vector3.one*.33f,step==2 ? teal : golden);
                            Ball(bird,new Vector3(0,.44f,.37f),new Vector3(.19f,.085f,.2f),clay);
                            for(int side=-1;side<=1;side+=2)
                                Ball(bird,new Vector3(.12f*side,.51f,.275f),Vector3.one*.047f,black);
                            Finish(bird);
                            break;
                    }
                }
            }
        }
    }
}
