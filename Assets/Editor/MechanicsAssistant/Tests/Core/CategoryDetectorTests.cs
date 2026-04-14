using NUnit.Framework;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.Tests.Core
{
    [TestFixture]
    public class CategoryDetectorTests
    {
        [Test]
        public void DetectCategory_MovementCode_ReturnsMovement()
        {
            // Arrange
            string movementCode = @"
public class ParkourMechanic : MonoBehaviour
{
    private Rigidbody rb;
    private float speed = 5f;

    void Update()
    {
        Vector3 moveDirection = Input.GetAxis(""Horizontal"") * transform.right;
        moveDirection += Input.GetAxis(""Vertical"") * transform.forward;

        rb.velocity = moveDirection * speed;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            rb.velocity += Vector3.up * 5f;
        }
    }
}";

            // Act
            var category = CategoryDetector.DetectCategory(movementCode);

            // Assert
            Assert.AreEqual(
                CategoryDetector.MechanicCategory.Movement,
                category,
                "Parkour code with velocity, speed, and moveDirection keywords should be detected as Movement"
            );
        }

        [Test]
        public void DetectCategory_PhysicsCode_ReturnsPhysics()
        {
            // Arrange
            string physicsCode = @"
public class FabricPhysicsMechanic : MonoBehaviour
{
    private Cloth cloth;
    private Rigidbody rb;

    void FixedUpdate()
    {
        Physics.OverlapSphere(transform.position, 5f);
        rb.AddForce(Vector3.down * 10f, ForceMode.Acceleration);

        cloth.enabled = true;
        rb.drag = 0.5f;
        rb.angularVelocity = Vector3.zero;
    }
}";

            // Act
            var category = CategoryDetector.DetectCategory(physicsCode);

            // Assert
            Assert.AreEqual(
                CategoryDetector.MechanicCategory.Physics,
                category,
                "Code with Rigidbody, Physics.OverlapSphere, AddForce, and cloth physics should be detected as Physics"
            );
        }

        [Test]
        public void DetectCategory_InteractionCode_ReturnsInteraction()
        {
            // Arrange
            string interactionCode = @"
public class DoorOpenerMechanic : MonoBehaviour
{
    private Animator animator;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(""Player""))
        {
            animator.SetTrigger(""Open"");
            Debug.Log(""Door opened"");
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (other.CompareTag(""Player""))
        {
            animator.SetBool(""PlayerInRange"", true);
        }
    }
}";

            // Act
            var category = CategoryDetector.DetectCategory(interactionCode);

            // Assert
            Assert.AreEqual(
                CategoryDetector.MechanicCategory.Interaction,
                category,
                "Door opener code with OnTriggerEnter and OnTriggerStay should be detected as Interaction"
            );
        }

        [Test]
        public void DetectCategory_EmptyOrNull_ReturnsInteractionDefault()
        {
            // Act & Assert
            Assert.AreEqual(
                CategoryDetector.MechanicCategory.Interaction,
                CategoryDetector.DetectCategory(""),
                "Empty string should default to Interaction category"
            );
            Assert.AreEqual(
                CategoryDetector.MechanicCategory.Interaction,
                CategoryDetector.DetectCategory(null),
                "Null code should default to Interaction category"
            );
            Assert.AreEqual(
                CategoryDetector.MechanicCategory.Interaction,
                CategoryDetector.DetectCategory("   "),
                "Whitespace-only string should default to Interaction category"
            );
        }

        [Test]
        public void GetCategoryFolder_ReturnsCorrectFolderNames()
        {
            // Assert
            Assert.AreEqual("Movement", CategoryDetector.GetCategoryFolder(CategoryDetector.MechanicCategory.Movement), "Movement category should map to 'Movement' folder");
            Assert.AreEqual("Physics", CategoryDetector.GetCategoryFolder(CategoryDetector.MechanicCategory.Physics), "Physics category should map to 'Physics' folder");
            Assert.AreEqual("Interaction", CategoryDetector.GetCategoryFolder(CategoryDetector.MechanicCategory.Interaction), "Interaction category should map to 'Interaction' folder");
        }

        [Test]
        public void DetectCategory_MixedMovementAndPhysics_ReturnsPhysics()
        {
            // Arrange - Code with both movement keywords (velocity) and physics keywords (rigidbody)
            string mixedCode = @"
public class MixedMechanic : MonoBehaviour
{
    private Rigidbody rb;

    void FixedUpdate()
    {
        rb.velocity = rb.velocity.normalized * 5f;
        rb.AddForce(Vector3.down * 10f);
    }
}";

            // Act
            var category = CategoryDetector.DetectCategory(mixedCode);

            // Assert
            Assert.AreEqual(
                CategoryDetector.MechanicCategory.Physics,
                category,
                "Physics keywords should take priority over movement keywords when both are present"
            );
        }
    }
}
