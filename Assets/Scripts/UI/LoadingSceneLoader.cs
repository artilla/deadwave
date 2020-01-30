using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Core;

namespace ARZombieShooter
{
    public class LoadingSceneLoader : MonoBehaviour
    {
        [HideInInspector]
        public static LoadingSceneLoader instance;

        [Header("Settings")]
        //public SceneSkipType SkipType = SceneSkipType.Button;
        [Range(0.5f, 7)] public float SceneSmoothLoad = 3;
        [Range(0.5f, 7)] public float FadeInSpeed = 2;
        [Range(0.5f, 7)] public float FadeOutSpeed = 2;
        public bool useTimeScale = false;
        [Header("Background")]
        public bool useBackgrounds = true;
        public bool ShowDescription = true;
        [Range(1, 60)] public float TimePerBackground = 5;
        [Range(0.5f, 7)] public float FadeBackgroundSpeed = 2;
        [Range(0.5f, 5)] public float TimeBetweenBackground = 0.5f;
        [Header("Tips")]
        public bool RandomTips = false;
        [Range(1, 60)] public float TimePerTip = 5;
        [Range(0.5f, 5)] public float FadeTipsSpeed = 2;
        [Header("Loading")]
        public bool FadeLoadingBarOnFinish = false;
        [Range(50, 1000)] public float LoadingCircleSpeed = 300;
        [TextArea(2, 2)] public string LoadingTextFormat = "{0}";

        [Header("Audio")]
        [Range(0.1f, 1)] public float AudioVolume = 1f;
        [Range(0.5f, 5)] public float FadeAudioSpeed = 0.5f;
        [Range(0.1f, 1)] public float FinishSoundVolume = 0.5f;
        [SerializeField] private AudioClip FinishSound = null;
        [SerializeField] private AudioClip BackgroundAudio = null;

        [Header("References")]
        [SerializeField] private Text SceneNameText = null;
        [SerializeField] private Text DescriptionText = null;
        [SerializeField] private Text ProgressText = null;
        [SerializeField] private Text TipText = null;
        [SerializeField] private Image BackgroundImage = null;
        [SerializeField] private Image FilledImage = null;
        [SerializeField] private Slider LoadBarSlider = null;
        [SerializeField] private GameObject ContinueUI = null;
        [SerializeField] private GameObject RootUI;
        [SerializeField] private GameObject FlashImage = null;
        [SerializeField] private GameObject SkipKeyText = null;
        [SerializeField] private RectTransform LoadingCircle = null;
        [SerializeField] private CanvasGroup LoadingCircleCanvas = null;
        [SerializeField] private CanvasGroup FadeImageCanvas = null;

        //private bl_SceneLoaderManager Manager = null;
        private AsyncOperation async;
        private bool isOperationStarted = false;
        private bool FinishLoad = false;
        private CanvasGroup RootAlpha;
        private CanvasGroup BackgroundAlpha = null;
        private CanvasGroup LoadingBarAlpha = null;
        private bool isTipFadeOut = false;
        private int CurrentTip = 0;
        private List<string> cacheTips = new List<string>();
        private int CurrentBackground = 0;
        private List<Sprite> cacheBackgrounds = new List<Sprite>();
        private AudioSource Source = null;
        private float lerpValue = 0;
        private bool canSkipWithKey = false;

        void Awake()
        {
            //Setup Audio Source
            Source = GetComponent<AudioSource>();
            Source.volume = 0;
            Source.loop = true;
            if (BackgroundAudio != null) { Source.clip = BackgroundAudio; }

            //Setup UI
            RootUI.SetActive(true);
            RootAlpha = RootUI.GetComponent<CanvasGroup>();
            if (ContinueUI != null)
            {
                ContinueUI.SetActive(false);
            }
            if (FlashImage != null) { FlashImage.SetActive(false); }
            if (FadeImageCanvas != null)
            {
                FadeImageCanvas.alpha = 1;
                StartCoroutine(FadeOutCanvas(FadeImageCanvas));
            }
            if (SkipKeyText != null) { SkipKeyText.SetActive(false); }
            if (LoadBarSlider != null) { LoadingBarAlpha = LoadBarSlider.GetComponent<CanvasGroup>(); }
            if (BackgroundImage != null) { BackgroundAlpha = BackgroundImage.GetComponent<CanvasGroup>(); }
            //if (Manager.HasTips) { cacheTips = Manager.TipsList; }
            if (FilledImage != null) { FilledImage.type = Image.Type.Filled; FilledImage.fillAmount = 0; }
            transform.SetAsLastSibling();
            RootUI.SetActive(false);
            instance = this;
        }

        void Update()
        {
            //Debug.Log("update: " + async);
            if (!isOperationStarted)
                return;
            if (async == null)
                return;
            
            UpdateUI();
            LoadingRotator();
            //SkipWithKey();
        }

        private void OnDestroy()
        {
            instance = null;
        }

        public void LoadLevel(string sceneName, string name, string description = null)
        {
            Debug.Log("LoadLevel:" + sceneName + ", name: " + name);
            SceneLoader.Load(sceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);

            //SetupUI(name, description);
            //StartCoroutine(StartAsyncOperation(sceneName));
        }

        public void LoadSelectLevelScene()
        {
            Debug.Log("LoadSelectLevelScene");
            SceneLoader.Load("SelectLevel", UnityEngine.SceneManagement.LoadSceneMode.Single);
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="name"></param>
        void SetupUI(string name, string description)
        {
            //if (BackgroundImage != null && useBackgrounds)
            //{
            //    if (info.Backgrounds.Length > 1)
            //    {
            //        cacheBackgrounds.AddRange(info.Backgrounds);
            //        StartCoroutine(BackgroundTransition());
            //        BackgroundImage.color = Color.white;
            //    }
            //    else if (info.Backgrounds != null && info.Backgrounds.Length > 0)
            //    {
            //        BackgroundImage.sprite = info.Backgrounds[0];
            //        BackgroundImage.color = Color.white;
            //    }
            //}
            if(name != null)
            {
                if (SceneNameText != null) { SceneNameText.text = name; }
            } else
            {
                SceneNameText.gameObject.SetActive(false);
            }

            if(DescriptionText != null )
            {
                if (description != null)
                {
                    if (ShowDescription) { DescriptionText.text = description; }
                    else
                    {
                        DescriptionText.text = string.Empty;
                    }
                }
                else
                {
                    DescriptionText.gameObject.SetActive(false);
                }
            }

            if (LoadBarSlider != null) { LoadBarSlider.value = 0; }
            if (ProgressText != null)
            {
                ProgressText.text = string.Format(LoadingTextFormat, 0);
            }
            //if (Manager.HasTips && TipText != null)
            //{
            //    if (RandomTips)
            //    {
            //        CurrentTip = Random.Range(0, cacheTips.Count);
            //        TipText.text = cacheTips[CurrentTip];
            //    }
            //    else
            //    {
            //        TipText.text = cacheTips[0];
            //    }
            //    StartCoroutine(TipsLoop());
            //}

            //Show all UI
            RootAlpha.alpha = 0;
            RootUI.SetActive(true);

            //start audio loop
            Source.Play();
            StartCoroutine(FadeAudio(true));
        }

        /// <summary>
        /// 
        /// </summary>
        void UpdateUI()
        {
            float Extra = 0.1f;
            float p = (async.progress + Extra); //Fix problem of 90%
            lerpValue = Mathf.Lerp(lerpValue, p, DeltaTime * SceneSmoothLoad);
            Debug.Log("[UpdateUI] async.isDone:" + async.isDone + ", lerpValue:" + lerpValue);
            if (async.isDone || lerpValue > 0.99f)
            {
                //Called one time what is inside in this function.
                if (!FinishLoad)
                {
                    OnFinish();
                }
            }

            if (FilledImage != null) { FilledImage.fillAmount = lerpValue; }
            if (LoadBarSlider != null) { LoadBarSlider.value = lerpValue; }
            if (ProgressText != null)
            {
                string percent = (lerpValue * 100).ToString("F0");
                ProgressText.text = string.Format(LoadingTextFormat, percent);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        void LoadingRotator()
        {
            //Debug.Log("[LoadingRotator]");
            if (LoadingCircle == null)
                return;

            LoadingCircle.Rotate(-Vector3.forward * DeltaTime * LoadingCircleSpeed);
        }

        /// <summary>
        /// 
        /// </summary>
        void OnFinish()
        {
            FinishLoad = true;
            if (FlashImage != null) { FlashImage.SetActive(true); }

            LoadNextScene();

            if (FinishSound != null) { AudioSource.PlayClipAtPoint(FinishSound, transform.position, FinishSoundVolume); }
            if (LoadingCircleCanvas != null) { StartCoroutine(FadeOutCanvas(LoadingCircleCanvas, 0.5f)); }
            if (LoadingBarAlpha != null && FadeLoadingBarOnFinish) { StartCoroutine(FadeOutCanvas(LoadingBarAlpha, 1)); }
        }

        /// <summary>
        /// 
        /// </summary>
        public void LoadNextScene()
        {
            //fade audio loop
            StartCoroutine(FadeAudio(false));
            StartCoroutine(LoadNextSceneIE());
        }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        private IEnumerator LoadNextSceneIE()
        {
            FadeImageCanvas.alpha = 0;
            while (FadeImageCanvas.alpha < 1)
            {
                FadeImageCanvas.alpha += DeltaTime * FadeInSpeed;
                yield return null;
            }
            async.allowSceneActivation = true;
        }

        /// <summary>
        /// 
        /// </summary>
        private IEnumerator StartAsyncOperation(string level)
        {
            while (RootAlpha.alpha < 1)
            {
                RootAlpha.alpha += DeltaTime * FadeInSpeed;
                yield return null;
            }
            async = SceneLoader.LoadSceneAsync(level);
            async.allowSceneActivation = false;
            Debug.Log("StartAsyncOperation/3");
            isOperationStarted = true;
            yield return null;
            //while (!async.isDone)
            //{
            //    yield return null;
            //}
        }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        IEnumerator FadeAudio(bool FadeIn)
        {
            if (BackgroundAudio == null)
                yield break;

            if (FadeIn)
            {
                while (Source.volume < AudioVolume)
                {
                    Source.volume += DeltaTime * FadeAudioSpeed;
                    yield return new WaitForEndOfFrame();
                }
            }
            else
            {
                while (Source.volume > 0)
                {
                    Source.volume -= DeltaTime * FadeAudioSpeed * 3;
                    yield return new WaitForEndOfFrame();
                }
            }
        }


        /// <summary>
        /// 
        /// </summary>
        private IEnumerator FadeOutCanvas(CanvasGroup alpha, float delay = 0)
        {
            yield return new WaitForSeconds(delay);
            while (alpha.alpha > 0)
            {
                alpha.alpha -= DeltaTime * FadeOutSpeed;
                yield return null;
            }
        }

        private float DeltaTime
        {
            get { return (useTimeScale) ? Time.deltaTime : Time.unscaledDeltaTime; }
        }
    }
}
