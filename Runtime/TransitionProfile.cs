using UnityEngine;

namespace UnityCoder.SimpleScreenTransition
{
    [CreateAssetMenu(menuName = "UnityCoder/Screen Transition Profile", fileName = "TransitionProfile")]
    public sealed class TransitionProfile : ScriptableObject
    {
        public TransitionSettings settings = new TransitionSettings();
    }
}
