using System;
using UnityEngine;

/// <summary>Campaign friend markers. The art builder attaches presentation to these exact transforms.</summary>
public static class CoopFriendBuilder
{
    public static readonly Vector3 CarryAnchor = new(0, -.27f, .09f);
    public static readonly Vector3 LeftCheekAnchor = new(-.205f, .008f, -.32f);
    public static readonly Vector3 RightCheekAnchor = new(.205f, .008f, -.32f);

    public static void Build(Transform parent)
    {
        if (parent == null) throw new ArgumentNullException(nameof(parent));
        // CoopFriendContent is at map (0,0,28). These local placements match Friend.txt.
        Transform friend = Marker(parent, "CoopFriend", new Vector3(0, 1.1f, 15));
        Marker(friend, "CoopFriendCarry", CarryAnchor);
        Marker(friend, "CoopFriendCheek_L", LeftCheekAnchor);
        Marker(friend, "CoopFriendCheek_R", RightCheekAnchor);
        Marker(parent, "CoopFriendPedestal_3", new Vector3(0, 1.1f, 15));
        Marker(parent, "CoopFriendPedestal_4", new Vector3(0, 1.1f, 24));
        Marker(parent, "CoopFriendPedestal_5", new Vector3(0, 1.1f, 46));
        Marker(parent, "CoopFriendTutorialTarget", new Vector3(0, 1.25f, 18));
        Marker(parent, "CoopFriendExitTarget", new Vector3(0, 1.2f, 54));
        CoopFriendArt.Apply(parent);
    }

    private static Transform Marker(Transform parent, string name, Vector3 position)
    {
        Transform existing = parent.Find(name);
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
        var marker = new GameObject(name).transform;
        marker.SetParent(parent, false);
        marker.localPosition = position;
        marker.localRotation = Quaternion.identity;
        marker.localScale = Vector3.one;
        return marker;
    }
}
