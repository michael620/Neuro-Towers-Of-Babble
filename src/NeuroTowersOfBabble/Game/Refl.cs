using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace NeuroTowersOfBabble.Game;

/// <summary>Cached access to the game's private members. A missing member throws with its name, so a game update shows up clearly in the log.</summary>
internal static class Refl
{
    private static readonly Dictionary<(Type, string), FieldInfo> Fields = new();
    private static readonly Dictionary<(Type, string), PropertyInfo> Props = new();
    private static readonly Dictionary<(Type, string), MethodInfo> Methods = new();

    public static T Get<T>(object obj, string field) => (T)FieldOf(obj.GetType(), field).GetValue(obj);

    public static T GetStatic<T>(Type type, string field) => (T)FieldOf(type, field).GetValue(null);

    public static void Set(object obj, string field, object? value) => FieldOf(obj.GetType(), field).SetValue(obj, value);

    public static T Prop<T>(object obj, string prop) => (T)PropOf(obj.GetType(), prop).GetValue(obj, null);

    public static T StaticProp<T>(Type type, string prop) => (T)PropOf(type, prop).GetValue(null, null);

    public static object? Call(object obj, string method, params object[] args) => MethodOf(obj.GetType(), method).Invoke(obj, args);

    public static TDelegate Delegate<TDelegate>(Type type, string method) where TDelegate : Delegate =>
        AccessTools.MethodDelegate<TDelegate>(MethodOf(type, method))
        ?? throw new MissingMethodException(type.FullName, method);

    private static FieldInfo FieldOf(Type type, string name) =>
        Cached(Fields, type, name, () => AccessTools.Field(type, name));

    private static PropertyInfo PropOf(Type type, string name) =>
        Cached(Props, type, name, () => AccessTools.Property(type, name));

    private static MethodInfo MethodOf(Type type, string name) =>
        Cached(Methods, type, name, () => AccessTools.Method(type, name));

    private static TInfo Cached<TInfo>(Dictionary<(Type, string), TInfo> cache, Type type, string name, Func<TInfo?> find)
        where TInfo : MemberInfo
    {
        if (cache.TryGetValue((type, name), out var info)) return info;
        info = find() ?? throw new MissingMemberException(type.FullName, name);
        cache[(type, name)] = info;
        return info;
    }
}
