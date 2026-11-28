using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ImpactAudio : MonoBehaviour
{
    [SerializeField] private AudioClip collisionClip;
    [SerializeField, Min(0f)] private float minimumVelocity = 2f;
    [SerializeField, Min(0.02f)] private float cooldown = 0.15f;
    [SerializeField, Range(0f, 0.25f)] private float pitchVariation = 0.08f;
    [SerializeField, Range(0f, 1f)] private float volume = 0.55f;

    private const int VoiceCount = 8;
    private readonly AudioSource[] voices = new AudioSource[VoiceCount];
    private readonly Dictionary<(int, int), float> nextImpactTimes = new();

    private void Awake()
    {
        for (int index = 0; index < voices.Length; index++)
        {
            GameObject voice = new GameObject("Impact Voice");
            voice.transform.SetParent(transform, false);
            AudioSource source = voice.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.7f;
            source.minDistance = 5f;
            source.maxDistance = 35f;
            source.dopplerLevel = 0f;
            source.clip = collisionClip;
            voices[index] = source;
        }
    }

    public void PlayImpact(Rigidbody body, Collision collision)
    {
        if (collision.contactCount == 0 || collision.relativeVelocity.sqrMagnitude < minimumVelocity * minimumVelocity)
        {
            return;
        }

        // Both rigidbodies can report one impact. Sort their IDs so either report matches.
        int bodyId = body.GetInstanceID();
        Object other = collision.rigidbody;
        if (other == null)
        {
            other = collision.collider;
        }

        int otherId = other.GetInstanceID();
        var pair = (Mathf.Min(bodyId, otherId), Mathf.Max(bodyId, otherId));
        if (nextImpactTimes.TryGetValue(pair, out float nextTime) && Time.fixedTime < nextTime)
        {
            return;
        }

        nextImpactTimes[pair] = Time.fixedTime + cooldown;
        ContactPoint contact = collision.GetContact(0);
        foreach (AudioSource voice in voices)
        {
            if (voice.isPlaying)
            {
                continue;
            }

            voice.transform.position = contact.point;
            voice.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            voice.volume = volume;
            voice.Play();
            return;
        }
    }
}
