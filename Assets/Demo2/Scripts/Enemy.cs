using System;
using UnityEngine;

namespace Demo2.Scripts
{
    public class Enemy : MonoBehaviour
    {
        public bool IsDead { get; private set; }
        [SerializeField] private float maxHp = 100f;
        [SerializeField] private float flashDuration = 0.12f;
        private Vector3 _originScale;
        private float _flashTimer=0;
        private Renderer _render;
        private Color _originColor;
        private float _currentHp;

        private void Start()
        {
            _currentHp = maxHp;
            _render = GetComponent<Renderer>();
            _originScale = transform.localScale;
            _originColor = _render.material.color;
        }

        private void Update()
        {
            if (_flashTimer > 0)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer < 0)
                {
                    transform.localScale = _originScale;
                    _render.material.color = _originColor;
                }
            }
        }

        public void TakeDamage(float damage)
        {
            if (IsDead) return;

            _currentHp -= damage;

            // 打击感反馈：瞬间亮白 + 像果冻一样横向压扁一点
            _flashTimer = flashDuration;
            if (_render != null) _render.material.color = Color.white * 2.2f;
            transform.localScale = new Vector3(
                _originScale.x * 1.2f,
                _originScale.y * 0.8f,
                _originScale.z * 1.2f
            );

            if (_currentHp <= 0f)
            {
                IsDead = true;
                Destroy(gameObject);
            }
        }
    }
}