using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using Photon.Pun;
using UnityEngine.VFX;


    public class Missile : MonoBehaviour 
    {
        [Header("REFERENCES")] 
        [SerializeField] private Rigidbody _rb;
        [SerializeField] public Target _target;

        [Header("MOVEMENT")] 
        [SerializeField] private float _speed = 15;
        [SerializeField] private float _rotateSpeed = 95;

        [Header("PREDICTION")] 
        [SerializeField] private float _maxDistancePredict = 100;
        [SerializeField] private float _minDistancePredict = 5;
        [SerializeField] private float _maxTimePrediction = 5;
        private Vector3 _standardPrediction, _deviatedPrediction;

        [Header("DEVIATION")] 
        [SerializeField] private float _deviationAmount = 50;
        [SerializeField] private float _deviationSpeed = 2;
        public GameObject Explosion;
        private bool rocketStop;
        public ParticleSystem system;
    public bool includeChildren = true;

        public GameObject rocketMode;

        private GameObject child;
        public GameObject decalExplosionPrefab;


        private void Start()
        {
            child = _target.transform.GetChild(1).gameObject;
            RocketDangerousWindowAnimationActivate();
        }

        private void FixedUpdate() {
            if (rocketStop) return;
            _rb.linearVelocity = transform.forward * _speed;

            var leadTimePercentage = Mathf.InverseLerp(_minDistancePredict, _maxDistancePredict, Vector3.Distance(transform.position, _target.transform.position));

            PredictMovement(leadTimePercentage);

            AddDeviation(leadTimePercentage);

            RotateRocket();
        }

        private void PredictMovement(float leadTimePercentage)
        {
            var predictionTime = Mathf.Lerp(0, _maxTimePrediction, leadTimePercentage);

            _standardPrediction = _target.Rb.position + _target.Rb.linearVelocity * predictionTime;
            _standardPrediction.y += 1f; // Add an offset of 1 unit to the Y position
        }
        private void AddDeviation(float leadTimePercentage) {
            var deviation = new Vector3(Mathf.Cos(Time.time * _deviationSpeed), 0, 0);
            
            var predictionOffset = transform.TransformDirection(deviation) * _deviationAmount * leadTimePercentage;

            _deviatedPrediction = _standardPrediction + predictionOffset;
        }

        private void RotateRocket() {
            var heading = _deviatedPrediction - transform.position;

            var rotation = Quaternion.LookRotation(heading);
            _rb.MoveRotation(Quaternion.RotateTowards(transform.rotation, rotation, _rotateSpeed * Time.deltaTime));
        }

        private void OnCollisionEnter(Collision collision) 
        {
            if (collision.gameObject.tag == "Player")
            {
                collision.gameObject.GetComponent<ThirdPersonCharacterCollisionManager>().Kill();
            }
            rocketMode.SetActive(false);
            GetComponent<BoxCollider>().isTrigger = true;
            _rb.constraints = RigidbodyConstraints.FreezeAll;
            system.Stop(includeChildren, ParticleSystemStopBehavior.StopEmitting);
            rocketStop = true;
            BombExplosion();
            RocketDangerousWindowAnimationHide();

            StartCoroutine(RocketDestroy());
        }

        private void OnDrawGizmos() 
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, _standardPrediction);
            Gizmos.color = Color.green;
            Gizmos.DrawLine(_standardPrediction, _deviatedPrediction);
        }

        public void BombExplosion()
        {
            Vector3 belongsPlayer_Position = new Vector3(transform.position.x, transform.position.y, transform.position.z);
            Instantiate(Explosion, belongsPlayer_Position, Quaternion.identity);

            Vector3 decalExplosionPrefab_Position = new Vector3(transform.position.x, decalExplosionPrefab.transform.position.y, transform.position.z);
            Instantiate(decalExplosionPrefab, decalExplosionPrefab_Position, Quaternion.Euler(new Vector3(90, 180, 0)));
        }

        public IEnumerator RocketDestroy()
        {
            yield return new WaitForSeconds (4.3f);
            Destroy(gameObject);
        }

        public void RocketDangerousWindowAnimationActivate()
        {
            child.GetComponent<NetUI>().RocketDangerousWindowAnimationPlay();
        }
        public void RocketDangerousWindowAnimationHide()
        {
            child.GetComponent<NetUI>().RocketDangerousWindowAnimationHidePlay();
        }
    }
