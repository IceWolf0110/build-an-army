using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Tundayne
{
    public class PlayerController : MonoBehaviour
    {
        private float moveSpeed = 5f;
        void Update()
        {
            // Lấy đầu vào từ trục ngang (mặc định là A/D hoặc mũi tên trái/phải)
            float horizontalInput = Input.GetAxis("Horizontal");

            // Tính toán vector di chuyển
            Vector3 movement = new Vector3(horizontalInput, 0f, 0f) * moveSpeed * Time.deltaTime;

            // Di chuyển đối tượng người chơi
            transform.Translate(movement);
        }
    }
}

