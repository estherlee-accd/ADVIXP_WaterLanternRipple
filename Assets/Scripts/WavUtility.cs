// WavUtility.cs
// Minimal WAV writer: converts AudioClip -> PCM16 WAV byte[]
using System;
using System.IO;
using UnityEngine;

public static class WavUtility
{
    public static byte[] FromAudioClip(AudioClip clip)
    {
        if (clip == null) return null;

        float[] samples = new float[clip.samples * clip.channels];
        clip.GetData(samples, 0);
        byte[] bytes = ConvertAndWrite(samples, clip.channels, clip.frequency);
        return bytes;
    }

    private static byte[] ConvertAndWrite(float[] samples, int channels, int sampleRate)
    {
        using (MemoryStream stream = new MemoryStream())
        using (BinaryWriter writer = new BinaryWriter(stream))
        {
            int sampleCount = samples.Length;
            short[] intData = new short[sampleCount];
            byte[] bytesData = new byte[sampleCount * 2];

            // convert to 16 bit
            const float rescale = 32767f;
            for (int i = 0; i < sampleCount; i++)
            {
                intData[i] = (short)(Mathf.Clamp(samples[i], -1f, 1f) * rescale);
            }
            Buffer.BlockCopy(intData, 0, bytesData, 0, bytesData.Length);

            // RIFF header
            writer.Write(System.Text.Encoding.UTF8.GetBytes("RIFF"));
            writer.Write(36 + bytesData.Length);
            writer.Write(System.Text.Encoding.UTF8.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.UTF8.GetBytes("fmt "));
            writer.Write(16); // subchunk1size
            writer.Write((short)1); // audio format = PCM
            writer.Write((short)channels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * channels * 2); // byte rate
            writer.Write((short)(channels * 2)); // block align
            writer.Write((short)16); // bits per sample
            writer.Write(System.Text.Encoding.UTF8.GetBytes("data"));
            writer.Write(bytesData.Length);
            writer.Write(bytesData);

            writer.Flush();
            return stream.ToArray();
        }
    }
}
