using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public class FreewalkMovementMode : MovementMode
    {
        Vector3 movement = Vector3.zero;

        public FreewalkMovementMode(MovementModeData data) : base(data)
        {

        }
 

        public override void ProcessPointerInput(Vector2 delta)
        {
            movement = new Vector3(delta.x, 0, delta.y);
        }

        public override void Update()
        {
            Position += movement.normalized * Time.deltaTime * ModeData.ForwardSpeed;
             if (Position.x < -10)
            {
                Position = Position.SetX(-10);
            }
            else if (Position.x > 10)
            {
                Position = Position.SetX(10);
            }
        }
    }
}
