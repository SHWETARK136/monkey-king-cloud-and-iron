using UnityEngine;

namespace MonkeyKing.Data
{
    public enum TransformationFormId
    {
        None = 0,
        StoneApe = 1,
        WindCicada = 2,
        IronLoong = 3,
        CinderHawk = 4
    }

    [CreateAssetMenu(fileName = "Form_", menuName = "MonkeyKing/Transformation Data")]
    public class TransformationData : ScriptableObject
    {
        public TransformationFormId formId = TransformationFormId.StoneApe;
        public string displayName = "Stone Ape";
        public float spiritCost = 40f;
        public float durationSeconds = 8f;
        public float moveSpeedMultiplier = 0.9f;
        public float damageMultiplier = 1.6f;
        public float staggerResistance = 1.0f;
        public Vector3 visualScale = new Vector3(1.5f, 1.45f, 1.5f);
        public Color tintColor = new Color(0.55f, 0.52f, 0.48f);
        [TextArea] public string loreNote = "[Canon-inspired curation] Selected from Wukong's 72 Earthly Transformations.";
    }
}
