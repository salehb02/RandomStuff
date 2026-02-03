using Cinemachine;
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

public class Minigun : MonoBehaviour
{
    [SerializeField] private CinemachineImpulseSource impulseSource;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI rpmText;
    [SerializeField] private Color normalColor;
    [SerializeField] private TMP_FontAsset normalFont;
    [SerializeField] private Color fireColor;
    [SerializeField] private TMP_FontAsset fireFont;
    [SerializeField] private Vector2 shakeAmount;
    [SerializeField] private float shakeSpeed;
    private Vector2 _initPos;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string valueAnim;
    [SerializeField] private float lerpSpeed;
    private float _currentValue;

    [Header("Rotor Configs")]
    [SerializeField] private Transform rotor;
    [SerializeField] private Vector3 rotationVector;
    [SerializeField] private float accelRPM;
    [SerializeField] private float decelRPM;
    [SerializeField] private float maxRPM;
    private float _currentRPM;

    [Header("Gatling Configs")]
    [SerializeField] private int fireRate = 6000;
    [SerializeField] private ParticleSystem particle;
    private bool _canFire;

    [Header("SFX")]
    [SerializeField] private RotorSFX[] rotorSFX;
    [SerializeField] private float rotorVolume;
    [SerializeField] private AudioClip[] fireClips;
    private AudioSource _fireSource;

    [Serializable]
    public class RotorSFX
    {
        public AudioClip Clip;
        public AnimationCurve Volume;
        public AnimationCurve Pitch;

        private AudioSource _source;

        public void InitSource(AudioSource source)
        {
            _source = source;
        }

        public void UpdateVolume(float value, float multiplier)
        {
            _source.volume = Volume.Evaluate(value) * multiplier;
            _source.pitch = Pitch.Evaluate(value);
        }
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        InitRotorSFX();

        _fireSource = gameObject.AddComponent<AudioSource>();

        StartCoroutine(FireCoroutine());

        _initPos = rpmText.rectTransform.anchoredPosition;
    }

    private void InitRotorSFX()
    {
        foreach (var item in rotorSFX)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.clip = item.Clip;
            source.Play();

            item.InitSource(source);
        }
    }

    private void Update()
    {
        var triggerHeld = Input.GetMouseButton(0);
        var targetRPM = triggerHeld ? maxRPM : 0f;

        _currentRPM = Mathf.MoveTowards(_currentRPM, targetRPM, (triggerHeld ? accelRPM : decelRPM) * Time.deltaTime);
        _currentValue = Mathf.MoveTowards(_currentValue, triggerHeld ? 1 : 0, lerpSpeed * Time.deltaTime);

        var degreesPerSecond = _currentRPM * 6f;
        rotor.Rotate(rotationVector * degreesPerSecond * Time.deltaTime);
        animator.SetFloat(valueAnim, _currentValue);

        _canFire = _currentRPM == maxRPM;

        foreach (var item in rotorSFX)
        {
            item.UpdateVolume(_currentRPM / maxRPM, rotorVolume);
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        rpmText.text = $"RPM: {Convert.ToInt32(_currentRPM)}";

        if (_canFire)
        {
            rpmText.font = fireFont;
            rpmText.color = fireColor;

            var randomX = Random.Range(-shakeAmount.x, shakeAmount.x);
            var randomY = Random.Range(-shakeAmount.y, shakeAmount.y);

            rpmText.rectTransform.anchoredPosition = _initPos + new Vector2(randomX, randomY);
        }
        else
        {
            rpmText.font = normalFont;
            rpmText.color = normalColor;

            rpmText.rectTransform.anchoredPosition = _initPos;
        }
    }

    private IEnumerator FireCoroutine()
    {
        while (true)
        {
            if (_canFire)
            {
                _fireSource.PlayOneShot(fireClips[Random.Range(0, fireClips.Length)]);

                if (!particle.isPlaying)
                    particle.Play();

                impulseSource.GenerateImpulse();

                yield return new WaitForSeconds(60 / fireRate);
            }
            else
            {
                particle.Stop();
                yield return null;
            }
        }
    }
}