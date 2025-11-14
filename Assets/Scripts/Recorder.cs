using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class Recorder : MonoBehaviour
{
    public string micDevice = null; // null = default
    public int sampleRate = 16000; // common for STT
    public int maxRecordingSeconds = 60;
    public AudioSource audioSource;
    public TranscriptionClient transcriptionClient;
    private AudioClip recording;
    private bool isRecording = false;
    private int recordedSamples = 0;

    void Start()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    public void StartRecording()
    {
        if (isRecording) return;
        if (Microphone.devices.Length == 0)
        {
            Debug.LogWarning("No microphone found.");
            return;
        }

        micDevice = micDevice ?? Microphone.devices[0];
        recording = Microphone.Start(micDevice, false, maxRecordingSeconds, sampleRate);
        isRecording = true;
        Debug.Log("Recording started with device: " + micDevice);
    }

    public void StopAndSend()
    {
        if (!isRecording) return;

        Microphone.End(micDevice);
        isRecording = false;

        if (recording == null)
        {
            Debug.LogWarning("No recording found.");
            return;
        }

        // Get number of samples actually recorded
        recordedSamples = Microphone.GetPosition(micDevice);
        if (recordedSamples <= 0)
        {
            Debug.LogWarning("No audio captured.");
            return;
        }

        // Create a trimmed AudioClip
        float[] samples = new float[recordedSamples * recording.channels];
        recording.GetData(samples, 0);
        AudioClip clipTrimmed = AudioClip.Create("recordedClip", recordedSamples, recording.channels, sampleRate, false);
        clipTrimmed.SetData(samples, 0);

        // Optionally play it back
        audioSource.clip = clipTrimmed;
        // audioSource.Play(); // uncomment if you want playback

        // Convert to WAV bytes
        byte[] wav = WavUtility.FromAudioClip(clipTrimmed);

        // Send to transcription client
        if (transcriptionClient != null)
            transcriptionClient.SendWavForTranscription(wav);
        else
            Debug.LogWarning("No TranscriptionClient assigned.");
    }
}
