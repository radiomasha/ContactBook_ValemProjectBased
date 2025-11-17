using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class MicManager : MonoBehaviour
{
    [Header("Mic/Recording")]
    public string micDevice = "";
    public int sampleRate = 16000;
    public int bufferSeconds = 10;

    [Header("VAD/Detection")]
    public float vadRMSThreshold = 0.001f;
    public int vadMinimumFrames = 3;
    public int frameSize = 512;
    public int hopSize = 256;

    [Header("Indicator")]
    public Image indicator;
    public Color idleColor = Color.red;
    public Color listeningIdle = Color.white;
    public Color listeningColor = Color.green;
    public Color twoSpeakersColor = Color.blue;
    public Color thinkingColor = Color.yellow;

    [Header("Two-speaker detection")]
    public float speakerDetectionTime = 10f;
    public int minDistinctSpeakerProfiles = 2;
    public int minVoicedFrames = 3;
    public float binWidth = 80f;
    public int twoSpeakerBufferFrames = 5;

    private AudioSource audioSource;
    private AudioClip micClip;
    private int micChannels = 1;
    private int micWritePos = 0;
    private float[] frameBuffer;
    private List<float> circularBuffer;
    private bool hasPermission = false;

    private int consecutiveSpeechFrames = 0;
    private bool isSpeaking = false;

    private Queue<float> pitchHistory = new Queue<float>();
    private Queue<float> vadHistory = new Queue<float>();
    private Queue<bool> twoSpeakerBufferQueue = new Queue<bool>();

    private int framesPerSecondEstimate => Mathf.Max(1, sampleRate / hopSize);
    private int maxHistoryFrames => Mathf.CeilToInt(speakerDetectionTime * framesPerSecondEstimate);

    private float twoSpeakerSince = -100f;
    private float twoSpeakerHighlightTime = 4f;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        frameBuffer = new float[Math.Max(1, frameSize)];
        circularBuffer = new List<float>(bufferSeconds * sampleRate * 2);
    }

    IEnumerator Start()
    {
#if UNITY_ANDROID || UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            float start = Time.realtimeSinceStartup;
            while (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)
                   && Time.realtimeSinceStartup - start < 10f)
                yield return null;
        }
        hasPermission = UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone);
#else
        hasPermission = true;
#endif

        if (!hasPermission)
        {
            Debug.LogError("[MicManager] Microphone permission not granted.");
            SetIndicatorColor(idleColor);
            yield break;
        }

        micDevice = string.IsNullOrEmpty(micDevice) ? ChoosePreferredMic() : micDevice;
        if (string.IsNullOrEmpty(micDevice))
        {
            Debug.LogError("[MicManager] No microphone device available to start.");
            SetIndicatorColor(idleColor);
            yield break;
        }

        micClip = Microphone.Start(micDevice, true, bufferSeconds, sampleRate);
        int safety = 0;
        while (Microphone.GetPosition(micDevice) <= 0 && safety++ < 300) yield return null;

        micChannels = Mathf.Max(1, micClip.channels);
        circularBuffer = new List<float>(bufferSeconds * sampleRate * micChannels);
        frameBuffer = new float[Math.Max(1, frameSize)];

        audioSource.clip = micClip;
        audioSource.loop = true;
        audioSource.mute = true;
        audioSource.Play();

        SetIndicatorColor(listeningIdle);
        Debug.Log($"[MicManager] Mic started: {micDevice}, {sampleRate}Hz, {micChannels}ch");
    }

    void Update()
    {
        if (!hasPermission || micClip == null || audioSource == null) return;

        int pos = Microphone.GetPosition(micDevice);
        if (pos < 0) return;

        int samplesToRead = pos - micWritePos;
        if (samplesToRead < 0) samplesToRead += micClip.samples;
        if (samplesToRead <= 0) return;

        float[] samples = new float[samplesToRead * micChannels];
        micClip.GetData(samples, micWritePos);

        circularBuffer.AddRange(samples);
        int maxSamples = bufferSeconds * sampleRate * micChannels;
        if (circularBuffer.Count > maxSamples) circularBuffer.RemoveRange(0, circularBuffer.Count - maxSamples);

        micWritePos = (micWritePos + samplesToRead) % micClip.samples;

        ProcessFrames();
    }

    void ProcessFrames()
    {
        int step = hopSize * micChannels;
        int frameRawSize = frameSize * micChannels;
        int processed = 0;
        float[] circArray = circularBuffer.ToArray();

        while (processed + frameRawSize <= circArray.Length)
        {
            for (int i = 0; i < frameSize; i++)
            {
                float sum = 0f;
                for (int c = 0; c < micChannels; c++)
                    sum += circArray[processed + i * micChannels + c];
                frameBuffer[i] = sum / micChannels;
            }

            float rms = ComputeRMS(frameBuffer);
            float pitchHz = PitchDetector.EstimatePitchHz(frameBuffer, sampleRate);
            bool frameIsSpeech = rms >= vadRMSThreshold || pitchHz > 80f;

            consecutiveSpeechFrames = frameIsSpeech ? consecutiveSpeechFrames + 1 : 0;

            if (!isSpeaking && consecutiveSpeechFrames >= vadMinimumFrames)
            {
                isSpeaking = true;
                SetIndicatorColor(listeningColor);
            }
            else if (isSpeaking && !frameIsSpeech && consecutiveSpeechFrames == 0)
            {
                isSpeaking = false;
                SetIndicatorColor(listeningIdle);
            }

            pitchHistory.Enqueue(pitchHz);
            vadHistory.Enqueue(frameIsSpeech ? 1f : 0f);
            if (pitchHistory.Count > maxHistoryFrames) pitchHistory.Dequeue();
            if (vadHistory.Count > maxHistoryFrames) vadHistory.Dequeue();

            // Two-speaker detection
            if (pitchHistory.Count >= maxHistoryFrames / 2)
            {
                bool likelyTwo = EvaluateTwoSpeakers(pitchHistory, vadHistory);

                twoSpeakerBufferQueue.Enqueue(likelyTwo);
                if (twoSpeakerBufferQueue.Count > twoSpeakerBufferFrames)
                    twoSpeakerBufferQueue.Dequeue();

                int trueCount = 0;
                foreach (var val in twoSpeakerBufferQueue) if (val) trueCount++;
                bool finalTwoSpeaker = trueCount >= (twoSpeakerBufferFrames / 2f);

                if (finalTwoSpeaker)
                {
                    twoSpeakerSince = Time.time;
                    SetIndicatorColor(twoSpeakersColor);
                }
            }

            processed += step;
        }

        if (processed > 0) circularBuffer.RemoveRange(0, Math.Min(processed, circularBuffer.Count));

        // Reset to normal color if two-speaker highlight expired
        if (Time.time - twoSpeakerSince > twoSpeakerHighlightTime)
        {
            SetIndicatorColor(isSpeaking ? listeningColor : listeningIdle);
        }
    }

    void OnDisable()
    {
        if (Microphone.IsRecording(micDevice)) Microphone.End(micDevice);
    }

    string ChoosePreferredMic()
    {
        string[] devices = Microphone.devices;
        if (devices == null || devices.Length == 0) return null;
        return devices[0];
    }

    static float ComputeRMS(float[] data)
    {
        float sum = 0f;
        for (int i = 0; i < data.Length; i++) sum += data[i] * data[i];
        return Mathf.Sqrt(sum / data.Length);
    }

    void SetIndicatorColor(Color color)
    {
        if (indicator != null) indicator.color = color;
    }

    bool EvaluateTwoSpeakers(Queue<float> pitchHistory, Queue<float> vadHistory)
    {
        float[] pitches = pitchHistory.ToArray();
        float[] vads = vadHistory.ToArray();

        List<float> voicedPitches = new List<float>();
        for (int i = 0; i < pitches.Length; i++)
            if (vads[i] > 0.5f && pitches[i] >= 90f && pitches[i] <= 400f)
                voicedPitches.Add(pitches[i]);

        if (voicedPitches.Count < minVoicedFrames * 3) return false;

        List<float> binCenters = new List<float>();
        List<int> binCounts = new List<int>();

        foreach (float p in voicedPitches)
        {
            bool placed = false;
            for (int b = 0; b < binCenters.Count; b++)
            {
                if (Mathf.Abs(binCenters[b] - p) <= binWidth)
                {
                    binCenters[b] = (binCenters[b] * binCounts[b] + p) / (binCounts[b] + 1);
                    binCounts[b]++;
                    placed = true;
                    break;
                }
            }
            if (!placed)
            {
                binCenters.Add(p);
                binCounts.Add(1);
            }
        }

        int significantBins = 0;
        for (int b = 0; b < binCenters.Count; b++)
            if (binCounts[b] >= minVoicedFrames * 2)
                significantBins++;

        if (significantBins < 2) return false;

        if (Mathf.Abs(binCenters[0] - binCenters[1]) < 60f) return false;

        int transitions = 0;
        for (int i = 1; i < vads.Length; i++)
            if (vads[i] > 0.5f && vads[i - 1] <= 0.5f)
                transitions++;

        float transitionRate = (float)transitions / Mathf.Max(1f, speakerDetectionTime);
        if (transitionRate < 0.08f) return false;

        return true;
    }

    public static class PitchDetector
    {
        public const float MinFreq = 50f;
        public const float MaxFreq = 500f;

        public static float EstimatePitchHz(float[] frame, int sampleRate)
        {
            int N = frame.Length;
            if (N < 2) return 0f;
            float mean = 0f;
            for (int i = 0; i < N; i++) mean += frame[i];
            mean /= N;
            for (int i = 0; i < N; i++) frame[i] -= mean;

            int minLag = Mathf.Max(2, (int)(sampleRate / MaxFreq));
            int maxLag = Mathf.Min(N - 2, (int)(sampleRate / MinFreq));
            double bestCorr = 0.0;
            int bestLag = 0;

            for (int lag = minLag; lag <= maxLag; lag++)
            {
                double corr = 0.0;
                for (int i = 0; i < N - lag; i++) corr += frame[i] * frame[i + lag];
                if (corr > bestCorr)
                {
                    bestCorr = corr;
                    bestLag = lag;
                }
            }

            if (bestLag <= 0 || bestCorr <= 1e-6) return 0f;
            float freq = sampleRate / (float)bestLag;
            if (freq < MinFreq || freq > MaxFreq) return 0f;
            return freq;
        }
    }
}