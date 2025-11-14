using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Text;
using TMPro;


public class TranscriptionClient : MonoBehaviour
{
    [Tooltip("HTTP endpoint that accepts a multipart/form-data 'file' and returns JSON {\"transcript\":\"...\"}")]
    public string transcriptionUrl = "https://your-server.example.com/transcribe";
    public TextMeshProUGUI transcriptText; // or TMPro
    public int timeoutSeconds = 30;

    public void SendWavForTranscription(byte[] wavBytes)
    {
        StartCoroutine(SendCoroutine(wavBytes));
    }

    private IEnumerator SendCoroutine(byte[] wavBytes)
    {
        if (string.IsNullOrEmpty(transcriptionUrl))
        {
            Debug.LogError("transcriptionUrl not set.");
            yield break;
        }

        WWWForm form = new WWWForm();
        // name "file" - change if your backend expects different key
        form.AddBinaryData("file", wavBytes, "recording.wav", "audio/wav");

        using (UnityWebRequest www = UnityWebRequest.Post(transcriptionUrl, form))
        {
            www.timeout = timeoutSeconds;
            // If your endpoint requires authorization:
            // www.SetRequestHeader("Authorization", "Bearer YOUR_API_KEY");

            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Transcription request failed: " + www.error);
                transcriptText.text = $"Error: {www.error}";
            }
            else
            {
                // Expect JSON like: { "transcript": "Hello world" }
                string json = www.downloadHandler.text;
                // quick parse (no JSON lib)
                string transcript = ParseTranscriptFromJson(json);
                transcriptText.text = transcript;
            }
        }
    }

    private string ParseTranscriptFromJson(string json)
    {
        // Very simple parse. Replace with JSONUtility or Newtonsoft for robustness.
        if (string.IsNullOrEmpty(json)) return "";
        int idx = json.IndexOf("\"transcript\"");
        if (idx >= 0)
        {
            int colon = json.IndexOf(':', idx);
            if (colon >= 0)
            {
                int firstQuote = json.IndexOf('"', colon + 1);
                int secondQuote = json.IndexOf('"', firstQuote + 1);
                int thirdQuote = json.IndexOf('"', secondQuote + 1);
                if (firstQuote >= 0 && thirdQuote >= 0)
                {
                    string result = json.Substring(secondQuote + 1, thirdQuote - (secondQuote + 1));
                    return UnityWebRequest.UnEscapeURL(result);
                }
            }
        }
        // fallback return entire json
        return json;
    }
}
