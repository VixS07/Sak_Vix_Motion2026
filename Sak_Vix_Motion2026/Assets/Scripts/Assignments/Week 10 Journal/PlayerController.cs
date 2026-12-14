using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    //inclass week 13
    public UnityEvent<VisualState> onVisualStateChange;


    Vector2 playerInput = new Vector2();
    Rigidbody2D rb;

    float maxSpeed = 8f;
    float accelerationTime = 0.6f;
    float decelerationTime = 0.5f;
    float maxAcceleration;
    float maxDeceleration;
    public Vector2 currentVelocity;

    float groundDist = 0.68f;
    public LayerMask ground;

    //gravity implimentation
    float gravity;
    float apexHeight = 8f;
    float apexTime = 1;
    float InitialJumpVelocity;

    float coyoteMaxTime = 1f;
    public float coyoteTime;

    public bool wasJumpTriggered;
    public float terminalSpeed;
    FacingDirection current;

    //dashing
    public bool dashing;
    public float dashTime;
    public float dashMaxTime;
    public float dashSpeed;

    //charge
    public float chargeSpeed;
    public bool isDashing;
    public float maxChargeSpeed;
    public float scaleChargeSpeed;

    //wall jump
    public bool onLeftWall;
    public bool onRightWall;
    public float wallDist;
    public float wallGravity;
    public float wallJumpLaunch;

    //trampoline
    public float trampolineDist;
    public LayerMask trampolineLayer;
    public float trampolineVelY;
    public bool storing;
    public bool firstBounce;
    public float bounceHeight;
    public bool bounced;

    public enum FacingDirection
    {
        left, right
    }

    public enum VisualState
    {
        idle, move, walk, jump
    }

    private VisualState currentVisualState = VisualState.idle;

    // Start is called before the first frame update
    void Start()
    {
        //movement
        rb = GetComponent<Rigidbody2D>();
        maxAcceleration = maxSpeed / accelerationTime;
        maxDeceleration = maxSpeed / decelerationTime;

        //gravity
        gravity = -2 * apexHeight / (Mathf.Pow(apexTime, 2));
        InitialJumpVelocity = 2 * apexHeight / apexTime;

        //making sure sprtint time is above sprint max time
        dashTime = dashMaxTime + 1f;
    }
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
            //ensure we dont get stuck in corners
            onLeftWall = false;
            onRightWall = false;
            bounced = false;
            firstBounce = false;
            bounceHeight = 20f;
        }
        ChargeUpdate();

        StateUpdate();


    }

    private void MovementUpdate(Vector2 playerInput)
    {
        currentVelocity.y = rb.linearVelocity.y;
        currentVelocity.y += gravity * Time.deltaTime;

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

        if (onTrampoline())
        {
            currentVelocity = Bounce(currentVelocity);
        }

        //moving the rigid body
        //https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/linearvelocity
        rb.linearVelocity = currentVelocity;

        if (OnWall())
        {
            bounced = false;
            firstBounce = false;
            bounceHeight = 20f;
        }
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
            //is this a regular ground jumo
            if (!OnWall())
            {
                //go up
                currentVelocity.y = InitialJumpVelocity;

            }

            //are we on the wall
            if (OnWall())
            {
                currentVelocity = WallJump(currentVelocity);
            }

            //reset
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
    public bool onTrampoline()
    {
        bool trampoline = Physics2D.Raycast(transform.position, Vector2.down, trampolineDist, trampolineLayer);
        return trampoline;
    }

    public Vector2 Bounce(Vector2 velocity)
    {
        if (!storing)
        {
            trampolineVelY = velocity.y;
            Debug.Log(trampolineVelY);
            storing = true;
        }
        if (storing && !firstBounce)
        {
            trampolineVelY *= -2f;
            velocity.y = trampolineVelY;
            firstBounce = true;
            storing = false;
            bounced = true;
        }

        else if (storing && firstBounce)
        {
            Debug.Log("boing");
            bounceHeight -= 1.5f;
            trampolineVelY = bounceHeight;
            velocity.y = trampolineVelY;
            storing = false;
        }

        return velocity;
    }

    public bool OnWall()
    {
        //checking towards the left
        if (Physics2D.Raycast(transform.position, Vector2.left, wallDist, ground)){
            onLeftWall = true;
        }
        //checking towards the right
        else if (Physics2D.Raycast(transform.position, Vector2.right, wallDist, ground)){
            onRightWall= true;
        }
        else
        {
            onRightWall = false;
            onLeftWall= false;
        }

        if(onLeftWall || onRightWall)
        {
            terminalSpeed = -2f;
            return true;
        }
        else
        {
            terminalSpeed = -10f;
            return false;
        }
    }
    private Vector2 WallJump(Vector2 currentVel)
    {
        //go up
        currentVel.y = InitialJumpVelocity;

        if (onLeftWall)
        {
            currentVel.x = wallJumpLaunch;
        }
        if (onRightWall)
        {
            currentVel.x = -wallJumpLaunch;
        }

        return currentVel;
    }

    public void ChargeUpdate()
    {
        //if we are holding k (charging up the dash), call charge
        if (Keyboard.current.kKey.isPressed)
        {
            //chargeTime += Time.deltaTime;
            chargeSpeed += (1f * Time.deltaTime) * scaleChargeSpeed;
        }

        if (chargeSpeed >= maxChargeSpeed)
        {
            chargeSpeed = maxChargeSpeed;
            Debug.Log("release to dash");
        }
        if (isDashing)
        {
            dashing = true;
        }
        if (Keyboard.current.kKey.wasReleasedThisFrame)
        {
            dashTime = 0f;
            isDashing = true;
        }

    }


    private Vector2 DashUpdate(Vector2 currentVelocity, Vector2 playerInput)
    {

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
            //chargeTime = 0;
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
    private void StateUpdate()
    {
        bool isWalking = IsWalking();
        bool isGrounded = IsGrounded();
        
        switch (currentVisualState)
        {
            case VisualState.idle:
                //do stuff because the character is idle
                if(isWalking)
                {
                    currentVisualState = VisualState.walk;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                if (!isGrounded)
                {
                    currentVisualState = VisualState.jump;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                break;

            case VisualState.walk:
                //do stuff because the character is walking
                if (!isWalking)
                {
                    currentVisualState = VisualState.idle;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                if (!isGrounded)
                {
                    currentVisualState = VisualState.jump;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                break;

            case VisualState.jump:
                //do stuff because the character is jumping

                if (isGrounded)
                {
                    if (isWalking)
                    {
                        currentVisualState = VisualState.walk;
                        onVisualStateChange.Invoke(currentVisualState);
                    }
                    else
                    {
                        currentVisualState = VisualState.idle;
                        onVisualStateChange.Invoke(currentVisualState);
                    }
                }
                break;
        }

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
        if (context.performed && coyoteTime < coyoteMaxTime && !dashing || context.performed && OnWall())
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
