using System;
using System.IO;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class Recorder : MonoBehaviour
{
    public string micDevice = null;
    public int sampleRate = 44100; // Whisper-safe & Unity-safe
    public int maxRecordingSeconds = 60;

    public AudioSource audioSource;
    public TranscriptionClient transcriptionClient;

    private AudioClip recording;
    public bool isRecording = false;

    void Start()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    public void StartRecording()
    {
        if (isRecording) return;

        if (Microphone.devices.Length == 0)
        {
            Debug.LogWarning("❌ No microphone found.");
            return;
        }

        micDevice = micDevice ?? Microphone.devices[0];

        Debug.Log("🎤 Starting recording with device: " + micDevice);

        recording = Microphone.Start(micDevice, false, maxRecordingSeconds, sampleRate);
        isRecording = true;

        // Delay-check frequency (Unity applies it AFTER a short delay)
        StartCoroutine(CheckMicFrequency());
    }

    private System.Collections.IEnumerator CheckMicFrequency()
    {
        yield return new WaitForSeconds(0.1f);

        if (recording != null)
            Debug.Log("📢 Mic actual frequency (Unity may override): " + recording.frequency);
    }

    public void StopAndSend()
    {
        if (!isRecording) return;

        // MUST get position BEFORE End()
        int recordedSamples = Microphone.GetPosition(micDevice);

        Debug.Log("⏹ Recorded samples BEFORE End(): " + recordedSamples);

        Microphone.End(micDevice);
        isRecording = false;

        if (recording == null || recordedSamples <= 0)
        {
            Debug.LogWarning("❌ No audio captured.");
            return;
        }

        // Extract raw samples
        float[] samples = new float[recordedSamples * recording.channels];
        recording.GetData(samples, 0);

        Debug.Log("📊 Channels: " + recording.channels);
        Debug.Log("📊 Frequency (trimmed clip will match this): " + recording.frequency);

        // Trimmed clip
        AudioClip trimmedClip = AudioClip.Create(
            "TrimmedRecording",
            recordedSamples,
            recording.channels,
            recording.frequency,
            false
        );

        trimmedClip.SetData(samples, 0);

        // Optional playback
        audioSource.clip = trimmedClip;
        // audioSource.Play();

        // Convert to WAV
        byte[] wavBytes = WavUtility.FromAudioClip(trimmedClip);

        Debug.Log("💾 WAV size (bytes): " + wavBytes.Length);

        // Send to Whisper
        if (transcriptionClient != null)
        {
            Debug.Log("📨 Sending audio to Whisper...");
            transcriptionClient.SendWavForTranscription(wavBytes);
        }
        else
        {
            Debug.LogError("❌ TranscriptionClient not assigned.");
        }
    }
}
