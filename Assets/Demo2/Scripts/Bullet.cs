using System;
using UnityEngine;

namespace Demo2.Scripts
{
    public class Bullet: MonoBehaviour
    {
        [Header("子弹参数")] 
        [SerializeField] private float speed=22f;

        [SerializeField] private float lifeTime = 2f;

        [Header("命中参数")]                                      // ★ 新增
        [SerializeField] private float damage = 35f;             // ★ 每颗子弹伤害
        [SerializeField] private float hitRadius = 0.4f;         // ★ 命中判定球半径（米）
        
        private float _turnSpeed; // 拐弯角速度（正数向右弯，负数向左弯）

        // 供开火脚本调用：给这颗子弹一个初始弧度
        public void SetCurve(float turnSpeed)
        {
            _turnSpeed = turnSpeed;
        }
        
        private void Start()
        {
            Destroy(gameObject,lifeTime);
        }

        private void Update()
        {
            // 如果有弧度：每帧慢慢转一点头，同时弧度逐渐衰减归零（避免原地转圈）
            if (Mathf.Abs(_turnSpeed) > 0.1f)
            {
                transform.Rotate(0f, _turnSpeed * Time.deltaTime, 0f);
                _turnSpeed = Mathf.Lerp(_turnSpeed, 0f, 2.8f * Time.deltaTime);
            }
            
            transform.position += transform.forward * speed * Time.deltaTime;
            CheckHit();
        }
        private void CheckHit()
        {
            // 以子弹为中心、hitRadius 为半径，扫描碰到的所有带 Collider 的物体
            Collider[] hits = Physics.OverlapSphere(transform.position, hitRadius);

            foreach (Collider col in hits)
            {
                // 只认身上挂了 EnemyHealth 且还活着的物体（地板、主角没有这个脚本，会自动忽略）
                if (col.TryGetComponent(out Enemy enemy) && !enemy.IsDead)
                {
                    enemy.TakeDamage(damage);

                    // （预留位：第 6 课就在这一行触发连锁闪电！）

                    Destroy(gameObject); // 打中就销毁子弹，防止一颗穿透打死一整排
                    return;
                }
            }
        }
    }
}