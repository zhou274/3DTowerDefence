using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace Demo2.Scripts
{
    public class PlayerController : MonoBehaviour
    {
        [Header("组件")] [SerializeField] private CharacterController cc;
        [Header("参数")] [SerializeField] private float moveSpeed;
        [SerializeField] private float rotateSpeed;
        
        [Header("射击参数")]
        [SerializeField] private GameObject bulletPrefab;   // 子弹预制体
        [SerializeField] private Transform muzzlePoint;     // 枪口位置
        [SerializeField] private float fireInterval = 0.18f;// 射击间隔（秒）

        private float _fireTimer;

        private void Update()
        {
            Move();
            HandleAimRotation();
            HandleShoot();
        }

        private void Move()
        {
            var x = Input.GetAxis("Horizontal");
            var z = Input.GetAxis("Vertical");
            var moveDir = new Vector3(x, 0, z);
            if (moveDir.sqrMagnitude < 0.001f)
                return;
            cc.Move(moveDir.normalized * moveSpeed * Time.deltaTime);
        }

        private void HandleAimRotation()
        {
            if (Camera.main == null)
                return;
            var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            var plane = new Plane(Vector3.up, transform.position);
            if (plane.Raycast(ray, out var distance))
            {
                var hitPoint = ray.GetPoint(distance);
                var lookDir = hitPoint - transform.position;
                lookDir.y = 0;
                if (lookDir.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(lookDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotateSpeed * Time.deltaTime);
                }
            }
            
        }
        private void HandleShoot()
        {
            // 冷却时间倒数
            if (_fireTimer > 0f)
            {
                _fireTimer -= Time.deltaTime;
            }

            // 按住鼠标左键（0 表示左键）且冷却结束时，从枪口发射一颗子弹
            if (Input.GetMouseButton(0) && _fireTimer <= 0f)
            {
                if (bulletPrefab == null || muzzlePoint == null) return;

                _fireTimer = fireInterval;
                // 发射 3 颗：左边斜着出去往右弯、中间直飞、右边斜着出去往左弯
                SpawnCurvedBullet(-24f,  90f); // 左弧
                SpawnCurvedBullet(  0f,   0f); // 中直
                SpawnCurvedBullet( 24f, -90f); // 右弧
            }
        }
        private void SpawnCurvedBullet(float angleOffset, float turnSpeed)
        {
            // 在枪口朝向基础上，偏转一个发射角
            Quaternion rot = muzzlePoint.rotation * Quaternion.Euler(0f, angleOffset, 0f);
            GameObject obj = Instantiate(bulletPrefab, muzzlePoint.position, rot);

            // 告诉这颗子弹飞行时往哪边拐弯
            if (obj.TryGetComponent(out Bullet bullet))
            {
                bullet.SetCurve(turnSpeed);
            }
        }
    }
}

