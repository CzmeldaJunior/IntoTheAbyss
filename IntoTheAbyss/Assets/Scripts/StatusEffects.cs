using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// GDD 6.3: the status effects that are active on this player right now.
// Only keeps track of them for the UI; what an effect does is up to the script that starts it.
public class StatusEffects : MonoBehaviour
{
    public class ActiveEffect
    {
        public StatusEffectData data;
        public float strength;
        public float duration;
        public float endTime;

        public float TimeLeft
        {
            get { return Mathf.Max(0f, endTime - Time.time); }
        }

        public string Description
        {
            get { return string.Format(CultureInfo.InvariantCulture, data.description, strength); }
        }
    }

    // Sorted by time left, the one that ends soonest is first.
    private List<ActiveEffect> _active = new List<ActiveEffect>();

    public event Action OnEffectsChanged;

    public IReadOnlyList<ActiveEffect> Active
    {
        get { return _active; }
    }

    // Starting an effect that is already active restarts its time.
    public void Add(StatusEffectData data, float strength, float duration)
    {
        if (data == null || duration <= 0f) return;

        ActiveEffect effect = _active.Find(active => active.data == data);

        if (effect == null)
        {
            effect = new ActiveEffect();
            effect.data = data;
            _active.Add(effect);
        }

        effect.strength = strength;
        effect.duration = duration;
        effect.endTime = Time.time + duration;

        _active.Sort((a, b) => a.endTime.CompareTo(b.endTime));

        OnEffectsChanged?.Invoke();
    }

    private void Update()
    {
        int removed = _active.RemoveAll(effect => effect.TimeLeft <= 0f);

        if (removed > 0)
        {
            OnEffectsChanged?.Invoke();
        }
    }
}
