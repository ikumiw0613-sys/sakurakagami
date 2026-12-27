using UnityEngine;
/// <summary>.smsh に付く情報: 材質の名前の並びと骨</summary>
public class ModelInfo : ScriptableObject { public string[] materials; public string[] bones; public int[] parents; public Vector3[] heads; }
