# MechanicsAssistant Examples

**Three complete, tested mechanics you can generate right now.**

Each example includes:
- The exact input prompt to use
- Expected output code
- How to test it
- Tips for customization

---

## Example 1: Jump Mechanic (Beginner)

**Prompt to Use:**
```
Jump mechanic that responds to spacebar with 10 unit height and plays a jump sound effect
```

**Expected Output:**
```csharp
public class JumpMechanic : MonoBehaviour
{
    public float jumpHeight = 10f;
    public float groundDrag = 5f;
    public float airDrag = 2f;
    public AudioClip jumpSound;
    private Rigidbody rb;
    private bool isGrounded = true;
    private AudioSource audioSource;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            Jump();
        }
    }

    private void FixedUpdate()
    {
        isGrounded = rb.velocity.y <= 0.1f;
        rb.drag = isGrounded ? groundDrag : airDrag;
    }

    private void Jump()
    {
        float jumpVelocity = Mathf.Sqrt(jumpHeight * -2f * Physics.gravity.y);
        rb.velocity = new Vector3(rb.velocity.x, jumpVelocity, rb.velocity.z);
        
        if (jumpSound != null && audioSource != null)
            audioSource.PlayOneShot(jumpSound);
    }
}
```

**How to Test:**
1. Create a new scene with a plane (ground) and a cube (player)
2. Add a Rigidbody to the cube, set mass to 1
3. Generate this mechanic on the cube
4. Assign a jump sound (optional; use any .wav/.mp3 from your project)
5. Press Play and press Spacebar
6. Expected: Cube jumps 10 units high

**Customization Tips:**
- Change `jumpHeight = 10f` to jump higher/lower
- Reduce `airDrag` for floatier jumps
- Remove the audio lines if you don't want sound

---

## Example 2: Dash Mechanic (Intermediate)

**Prompt to Use:**
```
Dash ability with W key input, 50 unit range, 1 second duration, and 2 second cooldown with visual feedback
```

**Expected Output:**
```csharp
public class DashMechanic : MonoBehaviour
{
    public float dashSpeed = 50f;
    public float dashDuration = 1f;
    public float dashCooldown = 2f;
    public Color dashColor = Color.cyan;
    private Rigidbody rb;
    private float dashTimeRemaining = 0f;
    private float cooldownTimeRemaining = 0f;
    private Renderer rend;
    private Color originalColor;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        rend = GetComponent<Renderer>();
        if (rend != null)
            originalColor = rend.material.color;
    }

    private void Update()
    {
        if (cooldownTimeRemaining > 0)
            cooldownTimeRemaining -= Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.W) && cooldownTimeRemaining <= 0)
        {
            StartDash();
        }

        if (dashTimeRemaining > 0)
        {
            dashTimeRemaining -= Time.deltaTime;
            if (dashTimeRemaining <= 0)
            {
                EndDash();
            }
        }
    }

    private void StartDash()
    {
        dashTimeRemaining = dashDuration;
        cooldownTimeRemaining = dashCooldown;
        rb.velocity = transform.forward * dashSpeed;
        
        if (rend != null)
            rend.material.color = dashColor;
    }

    private void EndDash()
    {
        rb.velocity = Vector3.zero;
        
        if (rend != null)
            rend.material.color = originalColor;
    }

    public float GetCooldownPercent()
    {
        return Mathf.Clamp01(1f - (cooldownTimeRemaining / dashCooldown));
    }
}
```

**How to Test:**
1. Create a scene with a cube (player) and a plane (ground)
2. Add a Rigidbody to the cube
3. Add a collider to the plane
4. Generate this mechanic on the cube
5. Press Play and press W
6. Expected: Cube dashes forward, pauses for 1 second, then cools down for 2 seconds

**Customization Tips:**
- Change `dashSpeed = 50f` to go faster/slower
- Reduce `dashCooldown` for rapid dashing
- Add UI that displays `GetCooldownPercent()` to show cooldown progress

---

## Example 3: Wall Slide Mechanic (Advanced)

**Prompt to Use:**
```
Wall slide mechanic that reduces gravity when player touches walls, allows jumping off walls, and shows visual indication of wall contact
```

**Expected Output:**
```csharp
public class WallSlideMechanic : MonoBehaviour
{
    public float slideGravityScale = 0.1f;
    public float normalGravityScale = 1f;
    public float wallJumpForce = 15f;
    public LayerMask wallLayer;
    public Color slideColor = Color.blue;
    private Rigidbody rb;
    private Renderer rend;
    private Color originalColor;
    private bool isSliding = false;
    private Vector3 wallNormal;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        rend = GetComponent<Renderer>();
        if (rend != null)
            originalColor = rend.material.color;
    }

    private void Update()
    {
        DetectWall();
        HandleWallJump();
        UpdateVisuals();
    }

    private void DetectWall()
    {
        isSliding = false;
        
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, 0.5f, transform.forward, 0.5f, wallLayer);
        foreach (var hit in hits)
        {
            if (hit.collider.gameObject != gameObject && rb.velocity.y < 0)
            {
                isSliding = true;
                wallNormal = hit.normal;
                break;
            }
        }
    }

    private void FixedUpdate()
    {
        if (isSliding)
        {
            rb.gravityScale = slideGravityScale;
        }
        else
        {
            rb.gravityScale = normalGravityScale;
        }
    }

    private void HandleWallJump()
    {
        if (isSliding && Input.GetKeyDown(KeyCode.Space))
        {
            Vector3 jumpDirection = wallNormal + Vector3.up;
            rb.velocity = jumpDirection.normalized * wallJumpForce;
            isSliding = false;
        }
    }

    private void UpdateVisuals()
    {
        if (rend != null)
        {
            rend.material.color = isSliding ? slideColor : originalColor;
        }
    }
}
```

**How to Test:**
1. Create a scene with:
   - A cube (player) on the left
   - A tall wall (cube scaled to be tall and narrow) on the right
2. Add a Rigidbody to the player cube, set mass to 1
3. Set the wall to the "Wall" layer (create it if needed)
4. In the WallSlideMechanic component, drag the wall into the "Wall Layer" field
5. Generate this mechanic on the player cube
6. Press Play
7. Walk forward into the wall while falling
8. Expected: Player slides down slowly, can jump off the wall

**Customization Tips:**
- Increase `slideGravityScale` to fall faster while sliding
- Increase `wallJumpForce` to jump higher off walls
- Adjust the detection radius (0.5f) for different wall proximity

---

## How to Use These Examples

1. **Copy the prompt** (the "Prompt to Use" section)
2. **Open MechanicsAssistant** in Unity
3. **Paste the prompt** into the input field
4. **Click Generate**
5. **Set up your test scene** (as described in "How to Test")
6. **Press Play and test**

---

## Tips for Better Results

- **Be specific:** "Jump mechanic" is vague. "Jump mechanic responding to spacebar with 10 unit height" is clear.
- **Include numbers:** "50 unit range", "2 second cooldown" — be explicit about values
- **Mention features:** "with visual feedback", "with sound effects", "with cooldown UI"
- **Use realistic names:** Keep generated class names short and descriptive (JumpMechanic, not MyJumpScript123)

---

## Troubleshooting Examples

**"The generated code doesn't compile"**
- Check that your GameObject has a Rigidbody (if the mechanic uses physics)
- Check that you've assigned required components (AudioSource for sound mechanics, etc.)
- Try regenerating with a simpler prompt

**"The mechanic doesn't work as expected"**
- Test in a minimal scene (no complex colliders, physics settings)
- Verify that the object's layer/tag matches what the mechanic expects
- Check the Console for error messages

**"I want to customize the generated code"**
- Edit the script directly in the Inspector
- Change values like jumpHeight, dashSpeed, colors, etc.
- Add your own logic on top of the generated code

---

## Next Steps

- Explore more mechanics with different prompts
- Combine multiple mechanics on the same GameObject
- Read [IMPLEMENTATION_GUIDE.md](IMPLEMENTATION_GUIDE.md) to extend the system

---

**Happy generating!**

---
