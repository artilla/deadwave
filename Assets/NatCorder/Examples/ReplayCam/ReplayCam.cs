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
        public Camera[] _cameras;

        private CameraInput     _cameraInput;
        private AudioInput      _audioInput;
        private AudioSource     _microphoneSource;
        private IMediaRecorder  _videoRecorder;        

        private IEnumerator Start () {
            if(recordMicrophone)
            {
                // Start microphone
                _microphoneSource = gameObject.AddComponent<AudioSource>();
                _microphoneSource.mute =
                _microphoneSource.loop = true;
                _microphoneSource.bypassEffects =
                _microphoneSource.bypassListenerEffects = false;
                _microphoneSource.clip = Microphone.Start(null, true, 10, AudioSettings.outputSampleRate);
                yield return new WaitUntil(() => Microphone.GetPosition(null) > 0);
                _microphoneSource.Play();
            }
        }

        private void OnDestroy () {
            // Stop microphone
            if(_microphoneSource) {
                _microphoneSource.Stop();
            }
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
            _videoRecorder = new MP4Recorder(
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
                    SavePayload _payload = new SavePayload("NatShare");
                    _payload.AddMedia(recordingPath);
                    var success = await _payload.Commit();
                    Debug.Log($"Successfully shared items: {success}");
                }
            );
            // Create recording inputs
            _cameraInput = new CameraInput(_videoRecorder, recordingClock, _cameras);
            _audioInput = recordMicrophone ? new AudioInput(_videoRecorder, recordingClock, _microphoneSource, true) : null;
            // Unmute microphone
            if(recordMicrophone)
            {
                _microphoneSource.mute = _audioInput == null;
            }
        }

        public void StopRecording () {
            // Stop recording
            _audioInput?.Dispose();
            _cameraInput.Dispose();
            _videoRecorder.Dispose();
            if (recordMicrophone)
            {
                // Mute microphone
                _microphoneSource.mute = true;
            }
        }
    }
}