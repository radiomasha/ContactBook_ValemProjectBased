using UnityEngine;
using OpenAI;
using OpenAI.Models;
using OpenAI.Chat;
using System.Collections.Generic;
using System.Threading.Tasks;
using Meta.WitAi.Json;
using Meta.WitAi;
using PassthroughCameraSamples;
using TMPro;
using UnityEngine.UI;
using Meta.WitAi.TTS.Utilities;

public class AIManager : MonoBehaviour
{
    public bool activateVoiceAfterResponse = true;
    public OpenAIConfiguration openAIconfiguration;
    public WakeWordManager wakeWordManager;
    public WebCamTextureManager webcamManager;

    public Toggle micToggle;

    public TextMeshProUGUI aiResponseText;
    public RawImage describePicture;

    public Texture2D debugPicture;

    public TTSSpeaker ttsSpeaker;

    private OpenAIClient openAI;
    private Texture2D picture;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        openAI = new OpenAIClient(openAIconfiguration);
        wakeWordManager.OnResponseDetected.AddListener(HandleResponse);
        aiResponseText.text = "";
    }

    public async void HandleResponse(WitResponseNode response)
    {
        micToggle.SetIsOnWithoutNotify(false);

        aiResponseText.text = "loading...";

        string result;

        result = await DescribeChatGPT(response.GetTranscription());
        
        Debug.Log("CHAT GPT RESPONSE : " + result);

        UpdateResultUI(result, picture);

        ttsSpeaker.Speak(result);

        if(activateVoiceAfterResponse)
        {
            wakeWordManager.Activate();
        }
    }

    public void ResetUI()
    {
        describePicture.enabled = false;
        aiResponseText.text = "";
        wakeWordManager.transcriptionText.text = "";

    }

    public void UpdateResultUI(string resultText, Texture2D resultTexture)
    {

        aiResponseText.text = resultText;

        if(resultTexture)
        {
            describePicture.enabled = true;
            describePicture.texture = resultTexture;
        }
        else
        {
            describePicture.enabled = false;
        }
    }

    public async Task<string> AskChatGPT(string input)
    {
        var messages = new List<Message>
        {
            new Message(Role.System, "You are a helpful voice assistant"),
            new Message(Role.User, input)
        };

        var request = new ChatRequest(messages, model: Model.GPT4oMini);
        var result = await openAI.ChatEndpoint.GetCompletionAsync(request);

        return result.FirstChoice.Message.ToString();
    }

    public async Task<string> DescribeChatGPT(string input)
    {
        if(Application.isEditor)
        {
            picture = debugPicture;
        }
        else
        {
            int width = webcamManager.WebCamTexture.width;
            int height = webcamManager.WebCamTexture.height;

            if (picture == null || picture.width != width || picture.height != height)
            {
                picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            }

            Color32[] pixels = new Color32[width * height];
            webcamManager.WebCamTexture.GetPixels32(pixels);

            picture.SetPixels32(pixels);
            picture.Apply();
        }

        var messages = new List<Message>
        {
            new Message(Role.System, "You are an AI assistant that can provide contextual information based on the provided image." +
            "Give an answer in less than 40 words."),
            new Message(Role.User, new List<Content>
            {
                input, picture
            })
        };

        var request = new ChatRequest(messages, model: Model.GPT4o);
        var result = await openAI.ChatEndpoint.GetCompletionAsync(request);

        return result.FirstChoice.Message.ToString();
    }
}
