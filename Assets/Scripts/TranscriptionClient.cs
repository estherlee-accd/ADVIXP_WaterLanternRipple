using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

public class TranscriptionClient : MonoBehaviour
{
    [Header("OpenAI Whisper STT Settings")]
    public string openaiApiKey = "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"; 
    private string transcriptionUrl = "https://api.openai.com/v1/audio/transcriptions";

    public TextMeshProUGUI transcriptText;
    public int timeoutSeconds = 30;

    public void SendWavForTranscription(byte[] wavBytes)
    {
        StartCoroutine(SendCoroutine(wavBytes));
    }

    private IEnumerator SendCoroutine(byte[] wavBytes)
    {
        if (string.IsNullOrEmpty(openaiApiKey))
        {
            Debug.LogError("OpenAI API key not set.");
            yield break;
        }

        // Build Whisper POST form
        WWWForm form = new WWWForm();
        form.AddField("model", "whisper-1");
        form.AddBinaryData("file", wavBytes, "audio.wav", "audio/wav");

        // Log which URL and GameObject are being used so we can find serialized overrides
        Debug.Log($"TranscriptionClient: sending transcription request to '{transcriptionUrl}' on GameObject '{gameObject.name}'");
        if (transcriptionUrl.Contains("your-server.example.com"))
        {
            Debug.LogWarning("TranscriptionClient: transcriptionUrl contains placeholder 'your-server.example.com' — check Inspector, scene and prefab overrides.");
            Debug.LogWarning(System.Environment.StackTrace);
        }

        using (UnityWebRequest www = UnityWebRequest.Post(transcriptionUrl, form))
        {
            www.timeout = timeoutSeconds;

            // REQUIRED for OpenAI Whisper
            www.SetRequestHeader("Authorization", "Bearer " + openaiApiKey);

            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                // Gather as much diagnostic info as we can to help track down connectivity issues
                string responseText = "<no downloadHandler>";
                try { responseText = www.downloadHandler != null ? www.downloadHandler.text : responseText; } catch { }

                string authHeader = "<n/a>";
                try { authHeader = www.GetRequestHeader("Authorization"); } catch { }

                Debug.LogError($"Whisper request failed. Result={www.result}, Error={www.error}, ResponseCode={www.responseCode}, URL={www.url}");
                Debug.LogError("Authorization header: " + authHeader);
                Debug.LogError("Response body: " + responseText);
                Debug.LogError("Internet reachability: " + Application.internetReachability);

                // Surface a concise message to the UI while logging details to the console
                transcriptText.text = $"Error: {www.error} (code: {www.responseCode})";
            }
            else
            {
                string json = www.downloadHandler.text;
                Debug.Log("🔍 Whisper JSON Response: " + json);
                string transcript = ParseWhisperResponse(json);
                transcriptText.text = transcript;
            }
        }
    }

    // Whisper response looks like: {"text":"hello world"}
    private string ParseWhisperResponse(string json)
    {
        int idx = json.IndexOf("\"text\"");
        if (idx < 0) return json;

        int colon = json.IndexOf(':', idx);
        int q1 = json.IndexOf('"', colon + 1);
        int q2 = json.IndexOf('"', q1 + 1);

        if (q1 >= 0 && q2 > q1)
            return json.Substring(q1 + 1, q2 - q1 - 1);

        return json;
    }
}
