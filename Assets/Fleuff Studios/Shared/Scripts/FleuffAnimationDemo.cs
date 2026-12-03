using UnityEngine;

namespace FleuffStudios
{
    /// <summary>
    /// Demo helper: plays each animation of a character in turn so the whole pack can be seen in the demo scene.
    /// Not needed in your game - use the Animator Controller (or play the clips) yourself.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class FleuffAnimationDemo : MonoBehaviour
    {
        [Tooltip("Looping animation states to cycle through.")]
        public string[] states = new string[0];
        [Tooltip("Play-once animation states (for example an egg hatching), shown between loops.")]
        public string[] onceStates = new string[0];
        [Tooltip("Seconds each looping animation is shown for.")]
        public float secondsEach = 2.5f;

        Animator _animator;
        int _index;
        float _timer;

        void Awake()
        {
            _animator = GetComponent<Animator>();
        }

        void Update()
        {
            int total = states.Length + onceStates.Length;
            if (total < 2) return;
            _timer += Time.deltaTime;
            if (_timer < secondsEach) return;
            _timer = 0f;
            _index = (_index + 1) % total;
            string next = _index < states.Length ? states[_index] : onceStates[_index - states.Length];
            _animator.Play(next, 0, 0f);
        }
    }
}
