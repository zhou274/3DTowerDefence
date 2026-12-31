using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Demo2.Scripts
{
    public class TopDownCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset;
        [SerializeField] private float smoothSpeed;
        [SerializeField] private float zoomSpeed;
        [SerializeField] private float maxZoom;
        [SerializeField] private float minZoom;
        private float _zoomFactor = 1;

        private void Start()
        {
            if (target != null)
            {
                transform.position = target.transform.position + offset * _zoomFactor;
                if (offset.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(-offset);
                }
            }
        }

        private void LateUpdate()
        {
            var scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                // 往前滚拉近（减小倍数），并用 Clamp 把距离锁在合理范围内
                _zoomFactor = Mathf.Clamp(_zoomFactor - scroll * zoomSpeed, minZoom, maxZoom);
            }

            var desirePos = target.transform.position + offset * _zoomFactor;
            transform.position = Vector3.Lerp(transform.position, desirePos, smoothSpeed * Time.deltaTime);
            if (offset.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(-offset);
            }
        }
    }
}
