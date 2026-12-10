using System;
using UnityEngine;

/// <summary>Gameplay-owned cooperative interaction markers, shared by release and art verification.</summary>
public static class SquishyCoopMarkers
{
    public static void Build(Transform content)
    {
        if (!content) throw new ArgumentNullException(nameof(content));
        var material = PortBuildCommon.Material("SquishyCoopMarker", new Color(.1f,.65f,.8f));
        foreach (int slot in new[] { 1, 2 })
        {
            float x = slot == 1 ? -1.3f : 1.3f;
            Cube(content,"SquishyReady_"+slot,new Vector3(x,.02f,4),new Vector3(1.3f,.04f,1.6f),material);
            Cube(content,"SquishyPanel_"+slot,new Vector3(x,1.1f,4),new Vector3(.5f,.5f,.08f),material);
            Remove(content,"SquishyRole_"+slot);
            PortBuildCommon.Text(content,"SquishyRole_"+slot,"PLAYER "+slot+"\nWAIT FOR PARTNER",
                new Vector3(x,.55f,3.965f),.055f);
        }
        Cube(content,"SquishyShield",new Vector3(0,1.4f,9),new Vector3(18,2.8f,.1f),material);
    }
    private static void Remove(Transform parent,string name)
    {
        var previous=parent.Find(name);
        if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
    }
    private static void Cube(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        Remove(parent,name);
        var marker=PortBuildCommon.Cube(parent,name,position,scale,material);
        UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
    }
}
