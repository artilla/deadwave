/* 
*   NatCorder
*   Copyright (c) 2019 Yusuf Olokoba
*/

namespace NatCorder.Examples {

    using UnityEngine;
    using System.Collections;
    using Clocks;
    using Inputs;
    using NatShare;

    public class ReplayCam : MonoBehaviour {

        [Header("Recording")]
        public int videoWidth = 1280;
        public int videoHeight = 720;
        public bool recordMicrophone;

        private IMediaRecorder videoRecorder;
        private CameraInput cameraInput;
        private AudioInput audioInput;
        private AudioSource microphoneSource;

        private IEnumerator Start () {
            // Start microphone
            microphoneSource = gameObject.AddComponent<AudioSource>();
            microphoneSource.mute =
            microphoneSource.loop = true;
            microphoneSource.bypassEffects =
            microphoneSource.bypassListenerEffects = false;
            microphoneSource.clip = Microphone.Start(null, true, 10, AudioSettings.outputSampleRate);
            yield return new WaitUntil(() => Microphone.GetPosition(null) > 0);
            microphoneSource.Play();
        }

        private void OnDestroy () {
            // Stop microphone
            microphoneSource.Stop();
            Microphone.End(null);
        }

        public void StartRecording () {
            if( videoWidth == 0 || videoHeight == 0 )
            {
                videoHeight = Screen.currentResolution.height;
                videoWidth = Screen.currentResolution.width;
            }
            // Start recording
            var frameRate = 30;
            var sampleRate = recordMicrophone ? AudioSettings.outputSampleRate : 0;
            var channelCount = recordMicrophone ? (int)AudioSettings.speakerMode : 0;
            var recordingClock = new RealtimeClock();
            videoRecorder = new MP4Recorder(
                videoWidth,
                videoHeight,
                frameRate,
                sampleRate,
                channelCount,
                async recordingPath => {
                    Debug.Log($"Saved recording to: {recordingPath}");
                    var prefix = Application.platform == RuntimePlatform.IPhonePlayer ? "file://" : "";
                    Handheld.PlayFullScreenMovie(recordingPath);
                    //SavePayload _payload = new SavePayload();
                    //Debug.Log($"Saved recording to: {recordingPath}" + ", _payload: " + _payload);
                    //_payload.AddMedia(recordingPath);
                    //_payload.Commit();
                    var payload = new SavePayload("NatShare");
                    payload.AddMedia($"{prefix}{recordingPath}");
                    var success = await payload.Commit();
                    Debug.Log($"Successfully shared items: {success}");
                }
            );
            // Create recording inputs
            cameraInput = new CameraInput(videoRecorder, recordingClock, Camera.main);
            audioInput = recordMicrophone ? new AudioInput(videoRecorder, recordingClock, microphoneSource, true) : null;
            // Unmute microphone
            microphoneSource.mute = audioInput == null;
        }

        public void StopRecording () {
            // Stop recording
            audioInput?.Dispose();
            cameraInput.Dispose();
            videoRecorder.Dispose();
            // Mute microphone
            microphoneSource.mute = true;
        }
    }
}