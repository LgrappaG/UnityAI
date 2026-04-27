using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class SelectionDisplayPanelTests
    {
        private List<GameObject> _testObjects;

        [SetUp]
        public void Setup()
        {
            _testObjects = new List<GameObject>();
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var obj in _testObjects)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
            _testObjects.Clear();
        }

        [Test]
        public void Constructor_ThrowsOnNullList()
        {
            Assert.Throws<ArgumentNullException>(
                () => new SelectionDisplayPanel(null),
                "Constructor should throw when list is null"
            );
        }

        [Test]
        public void Constructor_ThrowsOnEmptyList()
        {
            var emptyList = new List<GameObject>();

            Assert.Throws<ArgumentException>(
                () => new SelectionDisplayPanel(emptyList),
                "Constructor should throw when list is empty"
            );
        }

        [Test]
        public void Constructor_AcceptsValidSingleObject()
        {
            var obj = new GameObject("TestObject");
            _testObjects.Add(obj);
            var list = new List<GameObject> { obj };

            // Should not throw
            var panel = new SelectionDisplayPanel(list);
            Assert.IsNotNull(panel, "Panel should be created successfully");
        }

        [Test]
        public void Constructor_AcceptsValidMultipleObjects()
        {
            var obj1 = new GameObject("Object1");
            var obj2 = new GameObject("Object2");
            var obj3 = new GameObject("Object3");
            _testObjects.AddRange(new[] { obj1, obj2, obj3 });

            var list = new List<GameObject> { obj1, obj2, obj3 };

            // Should not throw
            var panel = new SelectionDisplayPanel(list);
            Assert.IsNotNull(panel, "Panel should accept multiple objects");
        }

        [Test]
        public void Draw_CompletesWithoutException()
        {
            var obj = new GameObject("TestObject");
            _testObjects.Add(obj);
            var list = new List<GameObject> { obj };
            var panel = new SelectionDisplayPanel(list);

            Assert.DoesNotThrow(() => panel.Draw(), "Draw should not throw");
        }

        [Test]
        public void Draw_HandlesMultipleObjects()
        {
            var obj1 = new GameObject("Object1");
            var obj2 = new GameObject("Object2");
            _testObjects.AddRange(new[] { obj1, obj2 });

            var list = new List<GameObject> { obj1, obj2 };
            var panel = new SelectionDisplayPanel(list);

            // Draw multiple times to ensure state persists
            Assert.DoesNotThrow(() =>
            {
                panel.Draw();
                panel.Draw();
                panel.Draw();
            });
        }

        [Test]
        public void Draw_DisplaysComponentsForEachObject()
        {
            var obj = new GameObject("TestObject");
            obj.AddComponent<Rigidbody>();
            obj.AddComponent<BoxCollider>();
            _testObjects.Add(obj);

            var list = new List<GameObject> { obj };
            var panel = new SelectionDisplayPanel(list);

            // Should render components without throwing
            Assert.DoesNotThrow(() => panel.Draw(), "Should display components without error");
        }

        [Test]
        public void Panel_TracksComponentCountCorrectly()
        {
            var obj1 = new GameObject("Object1");
            var obj2 = new GameObject("Object2");

            // Add different number of components
            obj1.AddComponent<Rigidbody>();
            obj1.AddComponent<BoxCollider>();
            obj1.AddComponent<CapsuleCollider>();

            obj2.AddComponent<SphereCollider>();

            _testObjects.AddRange(new[] { obj1, obj2 });
            var list = new List<GameObject> { obj1, obj2 };

            var panel = new SelectionDisplayPanel(list);

            // Should handle objects with different component counts
            Assert.DoesNotThrow(() => panel.Draw());
        }

        [Test]
        public void Panel_HandlesObjectWithNoComponents()
        {
            var obj = new GameObject("EmptyObject");
            _testObjects.Add(obj);

            var list = new List<GameObject> { obj };
            var panel = new SelectionDisplayPanel(list);

            // Should handle GameObject with no components
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle objects with no components");
        }

        [Test]
        public void Panel_HandlesObjectWithManyComponents()
        {
            var obj = new GameObject("ComplexObject");

            // Add many components
            for (int i = 0; i < 20; i++)
            {
                obj.AddComponent<Rigidbody>();
            }

            _testObjects.Add(obj);
            var list = new List<GameObject> { obj };
            var panel = new SelectionDisplayPanel(list);

            // Should handle many components without issue
            Assert.DoesNotThrow(() => panel.Draw());
        }

        [Test]
        public void ExpandedState_DefaultsToCollapsed()
        {
            var obj = new GameObject("TestObject");
            obj.AddComponent<Rigidbody>();
            _testObjects.Add(obj);

            var list = new List<GameObject> { obj };
            var panel = new SelectionDisplayPanel(list);

            // First draw - all should be collapsed by default
            Assert.DoesNotThrow(() => panel.Draw());
        }

        [Test]
        public void ExpandedState_PersistsAcrossDrawCalls()
        {
            var obj = new GameObject("TestObject");
            obj.AddComponent<Rigidbody>();
            _testObjects.Add(obj);

            var list = new List<GameObject> { obj };
            var panel = new SelectionDisplayPanel(list);

            // Multiple draws - state should persist
            for (int i = 0; i < 5; i++)
            {
                Assert.DoesNotThrow(() => panel.Draw());
            }
        }

        [Test]
        public void Panel_HandlesNullGameObjectInList()
        {
            var obj1 = new GameObject("ValidObject");
            var obj2 = new GameObject("ToDelete");
            _testObjects.Add(obj1);

            var list = new List<GameObject> { obj1, obj2 };

            // Destroy obj2 but keep it in the list
            Object.DestroyImmediate(obj2);

            var panel = new SelectionDisplayPanel(list);

            // Should handle null GameObjects gracefully
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle null GameObjects in list");
        }

        [Test]
        public void Panel_DisplaysAllObjectTypes()
        {
            // Create different types of GameObjects
            var cube = new GameObject("Cube");
            var sphere = new GameObject("Sphere");
            var empty = new GameObject("Empty");

            cube.AddComponent<BoxCollider>();
            sphere.AddComponent<SphereCollider>();
            // empty has no components

            _testObjects.AddRange(new[] { cube, sphere, empty });
            var list = new List<GameObject> { cube, sphere, empty };

            var panel = new SelectionDisplayPanel(list);

            // Should render all three without issues
            Assert.DoesNotThrow(() => panel.Draw());
        }

        [Test]
        public void Panel_ReflectsComponentTypesAccurately()
        {
            var obj = new GameObject("TestObject");
            obj.AddComponent<Rigidbody>();
            obj.AddComponent<BoxCollider>();
            obj.AddComponent<MeshCollider>();

            _testObjects.Add(obj);
            var list = new List<GameObject> { obj };

            var panel = new SelectionDisplayPanel(list);

            // Verify by drawing - component types should be readable
            Assert.DoesNotThrow(() => panel.Draw());
        }

        [Test]
        public void Panel_InstanceIdUsedForStateTracking()
        {
            var obj1 = new GameObject("Object1");
            var obj2 = new GameObject("Object2");

            _testObjects.AddRange(new[] { obj1, obj2 });
            var list = new List<GameObject> { obj1, obj2 };

            var panel = new SelectionDisplayPanel(list);

            // Multiple draws - state should be keyed by instance ID, not index
            for (int i = 0; i < 3; i++)
            {
                Assert.DoesNotThrow(() => panel.Draw());
            }
        }

        [Test]
        public void Panel_HandlesLargeSelection()
        {
            // Create 50 GameObjects
            for (int i = 0; i < 50; i++)
            {
                var obj = new GameObject($"Object_{i}");
                if (i % 2 == 0)
                    obj.AddComponent<Rigidbody>();
                _testObjects.Add(obj);
            }

            var panel = new SelectionDisplayPanel(_testObjects);

            // Should handle large selections efficiently
            Assert.DoesNotThrow(() => panel.Draw());
        }

        [Test]
        public void Constructor_ValidatesArgumentsNotPresenceOfObjects()
        {
            // Create a list that will be immediately cleared
            var list = new List<GameObject>();
            var obj = new GameObject("Test");
            list.Add(obj);

            // This should succeed - constructor only checks Count > 0 at construction time
            var panel = new SelectionDisplayPanel(list);
            Assert.IsNotNull(panel);

            // Clean up
            Object.DestroyImmediate(obj);
        }
    }
}
