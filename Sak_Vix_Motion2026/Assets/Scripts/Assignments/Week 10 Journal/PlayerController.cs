using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    Vector2 playerInput = new Vector2();
    Rigidbody2D rb;

    public float maxSpeed;
    public float accelerationTime;
    public float decelerationTime;
    float maxAcceleration;
    float maxDeceleration;
    public Vector2 currentVelocity;

    public float groundDist;
    public LayerMask ground;

    //gravity implimentation
    public float gravity;
    public float apexHeight;
    public float apexTime;
    public float InitialJumpVelocity;

    public float coyoteMaxTime;
    public float coyoteTime;

    bool wasJumpTriggered;
    public float terminalSpeed;
    FacingDirection current;

    //dashing
    public bool dashing;
    public float dashTime;
    public float dashMaxTime;
    public float dashSpeed;

    //charge
    public float chargeTime;
    public float chargeMaxTime;
    public float chargeSpeed;
    public bool isDashing;

    public enum FacingDirection
    {
        left, right
    }

    public enum MoveState
    {
        idle, move, walk, jump
    }

    private MoveState currentMoveState = MoveState.idle;

    // Start is called before the first frame update
    void Start()
    {
        //movement
        rb = GetComponent<Rigidbody2D>();
        maxAcceleration = maxSpeed / accelerationTime;
        maxDeceleration = maxSpeed / decelerationTime;

        //gravity
        gravity = -2 * apexHeight / ((apexTime)*(apexTime));
        InitialJumpVelocity = 2 * apexHeight / apexTime;

        //making sure sprtint time is above sprint max time
        dashTime = dashMaxTime + 1f;
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        //The input from the player needs to be determined and then passed in the to the MovementUpdate which should
        //manage the actual movement of the character.
        MovementUpdate(playerInput);
    }

    void Update()
    {
        //if were not on the ground, start counting up for coyote time
        if (!IsGrounded())
        {
            coyoteTime += Time.deltaTime;
        }
        //reset our time when were not jumping
        else if (IsGrounded() && !wasJumpTriggered)
        {
            coyoteTime = 0;
        }
        //if (dashing)
        //{
        //    dashTime += Time.deltaTime;
        //}
        //if(dashTime >= dashMaxTime)
        //{
        //    dashing = false;
        //    dashTime = dashMaxTime + 1f;
        //}
    }

    private void MovementUpdate(Vector2 playerInput)
    {
        currentVelocity.y = rb.linearVelocity.y;
        //if we are holding k (charging up the dash), call charge
        if (Keyboard.current.kKey.isPressed && !isDashing)
        {
            chargeTime += Time.deltaTime;
        }
        ChargeUpdate();

        //if we are dahsing, call upon dash movement
        if(dashing)
        {
            currentVelocity = DashUpdate(currentVelocity, playerInput);
        }

        //if we are not dashing then apply input stuff as normal for horizontal motion
        if (!dashing)
        {
            currentVelocity = WalkUpdate(currentVelocity, playerInput);
        }


        //moving the rigid body
        //https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/linearvelocity
        rb.linearVelocity = currentVelocity;
    }

    private Vector2 WalkUpdate(Vector2 currentVelocity, Vector2 playerInput)
    {
        //acceleration
        currentVelocity.x += playerInput.normalized.x * maxAcceleration * Time.deltaTime;

        //making sure we dont pass max when were not sprinting

        if (currentVelocity.x > maxSpeed)
        {
            currentVelocity.x = maxSpeed;
        }
        if (currentVelocity.x < -maxSpeed)
        {
            currentVelocity.x = -maxSpeed;
        }

        if (playerInput == Vector2.zero)
        {
            currentVelocity.x -= currentVelocity.normalized.x * maxDeceleration * Time.deltaTime;
            //making sure we decelerate properly
            if (currentVelocity.x < 0.1f && currentVelocity.x > -0.1f)
            {
                currentVelocity.x = 0f;
            }
        }

        if (wasJumpTriggered)
        {
            currentVelocity.y = InitialJumpVelocity;
            wasJumpTriggered = false;
        }

        //apply gravity

        currentVelocity.y += gravity * Time.deltaTime;

        if (currentVelocity.y < terminalSpeed)
        {
            currentVelocity.y = terminalSpeed;
        }

        return currentVelocity;
    }

    public void ChargeUpdate()
    {

        if(chargeTime >= chargeMaxTime)
        {
            chargeSpeed = 2;
            isDashing = true;
            dashTime = 0f;
        }
        if (isDashing)
        {
            chargeTime = 0f;
            dashing = true;
        }

    }


    private Vector2 DashUpdate(Vector2 currentVelocity, Vector2 playerInput)
    {
        //when we hold the k key, start charging up the charge 
        if (Keyboard.current.kKey.isPressed && chargeTime > chargeMaxTime)
        {
            chargeTime += Time.deltaTime;
        }

        //used facing direction since I know ive played games where im standing still and still able to dash
        //so I wanted to emulate that
        //dash towards the left
        if (current == FacingDirection.left)
        {
            currentVelocity.x = -dashSpeed - chargeSpeed;
        }
        //dash towards the right
        if(current == FacingDirection.right)
        {
            currentVelocity.x = dashSpeed + chargeSpeed;
        }
        //prevents diagonal dashing
        currentVelocity.y = 0;

        //increase our dash time tracker
        dashTime += Time.deltaTime;


        //turn off dashing when we pass the time
        if (dashTime >= dashMaxTime)
        {
            chargeSpeed = 0f;
            chargeTime = 0;
            dashing = false;
            isDashing = false;
        }

        return currentVelocity;
    }

    public bool IsWalking()
    {
        //is there no velocity pushing movement
        if(rb.linearVelocity.x == 0)
        {
            return false;
        }
        //there is velocity pushing movement
        else
        {
            return true;
        }
    }
    public bool IsGrounded()
    {
        //Debug.DrawLine(transform.position, transform.position + Vector3.down * groundDist, Color.rebeccaPurple);
        bool grounded = Physics2D.Raycast(transform.position, Vector2.down, groundDist, ground);
        return grounded;
    }

    public FacingDirection GetFacingDirection()
    {
        //dont move direction during dash so we have to finish the dash in the direction we're facing
        if (!dashing)
        {
            if (playerInput.x < 0)
            {
                current = FacingDirection.left;
            }
            else if (playerInput.x > 0)
            {
                current = FacingDirection.right;
            }
        }
        //theres no player input, return whatever it was last

        return current;
        
    }

    //code retrieved through last years repository 
    public void OnMove(InputAction.CallbackContext context)
    {
        if (context.performed || context.canceled)
        {
            //find out which way the player is trying to move and store it in a vector2
            playerInput = context.ReadValue<Vector2>();
        }

    }

    public void OnJump(InputAction.CallbackContext context)
    {
        //if we use jump input and were within the coyote time window
        //dont get jump input when we are dashing
        //had an issue where if i had jump input, it would just wait until after the dash is done to call it
        if (context.performed && coyoteTime < coyoteMaxTime && !dashing)
        {
            wasJumpTriggered = true;
            //when we do jump max out the time so we cant double jump
            coyoteTime = coyoteMaxTime;
        }
    }

    public void OnDash(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            dashing = true;
            dashTime = 0f;
        }
    }

}
