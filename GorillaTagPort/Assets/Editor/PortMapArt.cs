using System;
using System.Collections.Generic;
using UnityEngine;
using static PortArt;

internal static class PortMapArt
{
    internal static (Color ground, Color accent) Palette(string map) => map switch
    {
        "Survivor" => (new(.13f,.22f,.17f), new(.83f,.32f,.19f)),
        "Samurai" => (new(.33f,.23f,.16f), new(.25f,.65f,.29f)),
        "Echo" => (new(.12f,.15f,.24f), new(.58f,.40f,.84f)),
        "HoseCleaner" => (new(.24f,.35f,.39f), new(.43f,.24f,.13f)),
        "Plunger" => (new(.18f,.25f,.29f), new(.91f,.39f,.18f)),
        "Squishy" => (new(.53f,.35f,.59f), new(.97f,.46f,.55f)),
        "Fighting" => (new(.23f,.19f,.28f), new(.30f,.50f,.80f)),
        _ => throw new ArgumentException("Missing art palette for " + map)
    };

    internal static void Target(GameObject target, string map)
    {
        switch (map)
        {
            case "Samurai":
                Skin(target, "BambooStalk", Drum(0,0,0,.82f,1,.82f,.8f),
                    Drum(0,-.31f,0,.98f,.027f,.98f), Drum(0,0,0,.98f,.027f,.98f),
                    Drum(0,.30f,0,.98f,.027f,.98f));
                break;
            case "Echo":
                Skin(target, "EchoCrystals", Drum(-.22f,-.07f,0,.42f,.77f,.53f,12),
                    Drum(.15f,.01f,0,.56f,.97f,.70f,-12), Orb(0,-.27f,0,1,.5f,1));
                break;
            case "HoseCleaner":
                Skin(target, "DirtPlate", Disc(0,0,0,.98f,.86f,.98f),
                    Orb(-.24f,.25f,-.24f,.38f,.33f,.69f), Orb(.22f,-.19f,-.25f,.45f,.36f,.65f));
                break;
            case "Plunger":
                Skin(target, "PlungerSocket", Drum(0,-.13f,0,.55f,.74f,.54f),
                    Drum(0,.23f,0,.94f,.25f,.94f), Drum(0,.39f,0,.74f,.17f,.74f));
                break;
            default:
                throw new ArgumentException("Missing target art for " + map);
        }
    }

    internal static void Character(GameObject target, string map, bool ally = false)
    {
        if (ally)
            Skin(target, "SquishyAlly", Orb(0,.02f,0,1.05f,.93f,1.02f),
                Orb(-.32f,-.04f,-.34f,.38f,.35f,.29f), Orb(.32f,-.04f,-.34f,.38f,.35f,.29f),
                Orb(-.20f,.39f,0,.25f,.34f,.22f), Orb(.20f,.39f,0,.25f,.34f,.22f),
                Orb(-.16f,.13f,-.43f,.13f,.15f,.17f), Orb(.16f,.13f,-.43f,.13f,.15f,.17f));
        else if (map == "Fighting")
            Skin(target, "FightDummy", Drum(0,-.38f,0,.86f,.18f,.86f), Drum(0,-.26f,0,.27f,.34f,.27f),
                Orb(0,0,0,.83f,.56f,.72f), Orb(0,.31f,0,.60f,.37f,.61f),
                Orb(-.34f,.05f,-.26f,.36f,.24f,.55f), Orb(.34f,.05f,-.26f,.36f,.24f,.55f));
        else if (map == "Echo")
            Skin(target, "EchoHunter", Orb(0,.05f,0,.75f,.95f,.8f),
                Orb(-.3f,.16f,.04f,.46f,.46f,.55f), Orb(.3f,.16f,.04f,.46f,.46f,.55f),
                Orb(0,.26f,-.33f,.42f,.16f,.26f));
        else
            Skin(target, map + "Enemy", Orb(0,-.08f,0,.93f,.80f,.94f),
                Orb(0,.22f,-.14f,.66f,.55f,.66f), Orb(-.34f,.30f,-.02f,.23f,.37f,.27f),
                Orb(.34f,.30f,-.02f,.23f,.37f,.27f), Orb(0,.15f,-.42f,.42f,.20f,.25f));
    }

    internal static void DressCourse(Transform parent, string map)
    {
        var dark = new List<Part>();
        var light = new List<Part>();
        var surroundings = new List<Part>();
        switch (map)
        {
            case "Tower":
                for (int stage = 0; stage < 3; stage++)
                {
                    float x = stage * 12;
                    for (int level = 0; level < 5 + stage; level++)
                    {
                        dark.Add(Drum(x,1 + level * 2.45f,6,1.25f,2.5f,1.25f));
                        light.Add(Drum(x,1.9f + level * 2.45f,6,1.42f,.15f,1.42f));
                    }
                    dark.Add(Orb(x-2.9f,-.28f,7,1.7f,1.6f,2));
                    dark.Add(Orb(x+2.9f,-.33f,7.5f,2,1.8f,2));
                    surroundings.Add(Orb(x,-2.5f,6,9,6,11));
                    surroundings.Add(Orb(x-3,-1.3f,9,4.6f,3,6));
                }
                break;
            case "Cart":
                for (int i = 0; i < 11; i++)
                {
                    float z = 9 + i * 5;
                    float y = 4 - (z - 35) * .13165f;
                    light.Add(Slab(0,y+.19f,z,.13f,.012f,2));
                    dark.Add(Drum(-4,y-.5f,z,.55f,3,.55f));
                    dark.Add(Drum(4,y-.5f,z,.55f,3,.55f));
                    float side = i % 2 == 0 ? -1 : 1;
                    surroundings.Add(Orb(side*(7+i%3),y-3,z,7,7+i%4,9));
                }
                for (int i = 0; i < 3; i++)
                {
                    float z = 20 + i * 20;
                    AddArch(light, 0, 4-(z-35)*.13165f, z, 6.8f, 3.8f);
                }
                break;
            case "Magnetic":
                for (int i = 0; i < 3; i++)
                {
                    float x = i % 2 == 0 ? -2.5f : 2.5f;
                    float z = 18 + i * 13;
                    for (int fin = -2; fin <= 2; fin++)
                        light.Add(Drum(x,2.47f,z + fin * .9f,.89f,.19f,.35f));
                    AddArch(dark, 0, 0, z, 8.4f, 4.6f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        surroundings.Add(Drum(side*6, .7f, z, 3, 3.9f, 3));
                        light.Add(Drum(side*6, 2.7f, z, 2.2f, .22f, 2.2f));
                        light.Add(Slab(side*3.75f,.026f,z,.17f,.025f,4.5f));
                    }
                }
                break;
            case "Survivor":
            case "Squishy":
            case "Fighting":
                float radius = map == "Fighting" ? 4.6f : map == "Squishy" ? 8f : 12f;
                float center = map == "Fighting" ? 10f : 17f;
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * Mathf.PI / 8;
                    float x = Mathf.Sin(angle) * radius;
                    float z = center + Mathf.Cos(angle) * radius;
                    light.Add(Slab(x,.045f,z, radius * .31f,.02f,.16f, angle * Mathf.Rad2Deg));
                    if (i % 4 == 0)
                        dark.Add(map == "Squishy" ? Orb(x,-.12f,z,1.4f,.8f,1.4f) : Drum(x,-.14f,z,.83f,.32f,.83f));
                }
                AddArch(dark, 0, 0, 3.1f, 6.6f, 3.7f);
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 6;
                    float x = Mathf.Sin(angle) * 15.8f;
                    float z = 16 + Mathf.Cos(angle) * 15.8f;
                    if (z < 3) continue;
                    float height = 3.2f + i % 3 * .85f;
                    surroundings.Add(map == "Fighting"
                        ? Drum(x, height*.4f, z, 1.2f, height, 1.2f)
                        : Orb(x, height*.23f, z, 4.1f, height, 4.3f));
                    if (map == "Squishy")
                        light.Add(Orb(x,height*.68f,z,.85f,1,.85f));
                    if (map == "Fighting")
                        light.Add(Drum(x,height*.9f,z,1.5f,.18f,1.5f));
                }
                break;
            default:
                for (int i = 0; i < 6; i++)
                {
                    float z = 8 + i * 7.8f;
                    if (map == "Samurai")
                    {
                        AddArch(dark,0,0,z,8.6f,3.6f);
                        light.Add(Orb(-4.6f,.35f,z+.8f,1.5f,1.6f,1.6f));
                        light.Add(Orb(4.6f,.35f,z-.8f,1.6f,1.8f,1.5f));
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float x = side * 6.5f;
                            surroundings.Add(Drum(x,1.25f,z,.52f,3.1f,.52f,side*9));
                            surroundings.Add(Orb(x,3.1f,z,3.7f,1.8f,3.6f));
                        }
                        light.Add(Orb(0,.005f,z,2,.09f,1.3f));
                    }
                    else if (map == "Echo")
                    {
                        dark.Add(Orb(-4.7f,1.4f,z,2.3f,4.3f,4.0f));
                        dark.Add(Orb(4.7f,1.7f,z+1,2.4f,4.9f,4.5f));
                        light.Add(Drum(-4.4f,1,z-.3f,.64f,2.7f,.6f,-18));
                        surroundings.Add(Orb(-2.35f,4.75f,z,5.8f,3.3f,8.7f));
                        surroundings.Add(Orb(2.8f,5.25f,z+.8f,5.6f,3.8f,8.2f));
                    }
                    else
                    {
                        AddArch(dark,0,0,z,8.7f,4.5f);
                        light.Add(Drum(-4.35f,.47f,z+.7f,.78f,.92f,.78f));
                        light.Add(Drum(4.35f,.47f,z-.7f,.78f,.92f,.78f));
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float x = side * 4.95f;
                            surroundings.Add(Drum(x,.45f,z,.72f,7.5f,.72f,0,90));
                            light.Add(Drum(x,.45f,z-3,.94f,.26f,.94f,0,90));
                        }
                    }
                }
                break;
        }

        (Color shadow, Color detail) colors = map switch
        {
            "Tower" => (new(.30f,.25f,.21f), new(.63f,.44f,.25f)),
            "Cart" => (new(.20f,.28f,.36f), new(1,.78f,.28f)),
            "Magnetic" => (new(.23f,.29f,.35f), new(.66f,.86f,1)),
            "Survivor" => (new(.24f,.32f,.19f), new(.87f,.72f,.30f)),
            "Squishy" => (new(.90f,.58f,.81f), new(1,.85f,.46f)),
            "Fighting" => (new(.39f,.19f,.31f), new(1,.37f,.55f)),
            "Samurai" => (new(.53f,.19f,.13f), new(.24f,.44f,.25f)),
            "Echo" => (new(.22f,.20f,.33f), new(.55f,.43f,.92f)),
            "HoseCleaner" => (new(.30f,.46f,.51f), new(.45f,.83f,.90f)),
            _ => (new(.24f,.34f,.35f), new(.95f,.62f,.25f))
        };
        Scenery(parent,map+"Scenery",PortBuildCommon.Material(map+"ArtShadow",colors.shadow),dark);
        Scenery(parent,map+"Trim",PortBuildCommon.Material(map+"ArtDetail",colors.detail),light);
        Color background = Color.Lerp(colors.shadow, colors.detail, .24f);
        Scenery(parent,map+"Surroundings",PortBuildCommon.Material(map+"ArtBackground",background),surroundings);
    }

    private static void AddArch(List<Part> parts, float x, float y, float z, float width, float height)
    {
        float half = width * .5f;
        parts.Add(Drum(x-half,y+height*.5f,z,.38f,height,.38f));
        parts.Add(Drum(x+half,y+height*.5f,z,.38f,height,.38f));
        parts.Add(Drum(x,y+height,z,.35f,width+.65f,.35f,90));
    }
}
