using NUnit.Framework;
using UnityEngine;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.Tests.Core
{
    [TestFixture]
    public class UndoManagerTests
    {
        private UndoManager _undoManager;
        private GameObject _testGameObject;

        [SetUp]
        public void Setup()
        {
            _undoManager = new UndoManager(5);  // Create with 5-action limit
            _testGameObject = new GameObject("TestObject");
        }

        [TearDown]
        public void Cleanup()
        {
            if (_testGameObject != null)
                Object.DestroyImmediate(_testGameObject);
        }

        [Test]
        public void RecordAction_AddsActionToHistory()
        {
            // Arrange
            var action = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));

            // Act
            _undoManager.RecordAction(action);

            // Assert
            Assert.AreEqual(1, _undoManager.GetHistoryCount(), "History should contain 1 action after recording");
            Assert.IsTrue(
                _undoManager.CanUndo(),
                "CanUndo should return true when history contains actions"
            );
        }

        [Test]
        public void RecordAction_MultipleActions_MaintainsOrder()
        {
            // Arrange
            var action1 = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));
            var action2 = new RemoveScriptAction(_testGameObject, typeof(Animator));
            var action3 = new RemoveScriptAction(_testGameObject, typeof(BoxCollider));

            // Act
            _undoManager.RecordAction(action1);
            _undoManager.RecordAction(action2);
            _undoManager.RecordAction(action3);

            // Assert
            Assert.AreEqual(3, _undoManager.GetHistoryCount(), "History should contain 3 actions");
            Assert.AreEqual(
                action3.Description,
                _undoManager.GetMostRecentActionDescription(),
                "Most recent action should be action3"
            );
        }

        [Test]
        public void RecordAction_ExceedsMaxSize_EvictsOldestAction()
        {
            // This test verifies LRU eviction with max size of 5
            // Arrange
            var actions = new UndoAction[7];
            for (int i = 0; i < 7; i++)
            {
                actions[i] = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));
            }

            // Act
            for (int i = 0; i < 7; i++)
            {
                _undoManager.RecordAction(actions[i]);
            }

            // Assert
            Assert.AreEqual(
                5,
                _undoManager.GetHistoryCount(),
                "History should not exceed max size of 5 (oldest 2 should be evicted)"
            );
            Assert.AreEqual(
                actions[6].Description,
                _undoManager.GetMostRecentActionDescription(),
                "Most recent action should be actions[6] (oldest 2 were evicted)"
            );
        }

        [Test]
        public void UndoN_SingleAction_RemovesActionFromHistory()
        {
            // Arrange
            var action = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));
            _undoManager.RecordAction(action);

            Assert.AreEqual(1, _undoManager.GetHistoryCount(), "Setup: Should have 1 action");

            // Act
            _undoManager.UndoN(1);

            // Assert
            Assert.AreEqual(
                0,
                _undoManager.GetHistoryCount(),
                "History should be empty after undoing the single action"
            );
            Assert.IsFalse(
                _undoManager.CanUndo(),
                "CanUndo should return false when history is empty"
            );
        }

        [Test]
        public void UndoN_MultipleActions_RemovesInReverseOrder()
        {
            // Arrange - Add 3 actions
            var action1 = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));
            var action2 = new RemoveScriptAction(_testGameObject, typeof(Animator));
            var action3 = new RemoveScriptAction(_testGameObject, typeof(BoxCollider));

            _undoManager.RecordAction(action1);
            _undoManager.RecordAction(action2);
            _undoManager.RecordAction(action3);

            Assert.AreEqual(3, _undoManager.GetHistoryCount(), "Setup: Should have 3 actions");

            // Act - Undo 2 actions (should remove action3, then action2)
            _undoManager.UndoN(2);

            // Assert
            Assert.AreEqual(
                1,
                _undoManager.GetHistoryCount(),
                "History should contain 1 action after undoing 2 of 3"
            );
            Assert.AreEqual(
                action1.Description,
                _undoManager.GetMostRecentActionDescription(),
                "Most recent action should be action1 after action2 and action3 are undone"
            );
        }

        [Test]
        public void UndoN_MoreThanAvailable_UndosAllAvailable()
        {
            // Arrange - Add 2 actions
            var action1 = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));
            var action2 = new RemoveScriptAction(_testGameObject, typeof(Animator));

            _undoManager.RecordAction(action1);
            _undoManager.RecordAction(action2);

            Assert.AreEqual(2, _undoManager.GetHistoryCount(), "Setup: Should have 2 actions");

            // Act - Request undo of 5 actions, but only 2 available
            _undoManager.UndoN(5);

            // Assert
            Assert.AreEqual(
                0,
                _undoManager.GetHistoryCount(),
                "All 2 actions should be undone even though 5 were requested"
            );
        }

        [Test]
        public void UndoN_InvalidCount_HandlesGracefully()
        {
            // Arrange
            var action = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));
            _undoManager.RecordAction(action);

            // Act & Assert
            _undoManager.UndoN(0);  // Should warn but not crash
            Assert.AreEqual(
                1,
                _undoManager.GetHistoryCount(),
                "History should be unchanged when undoing 0 actions"
            );

            _undoManager.UndoN(-5);  // Should warn but not crash
            Assert.AreEqual(
                1,
                _undoManager.GetHistoryCount(),
                "History should be unchanged when undoing negative count"
            );
        }

        [Test]
        public void Clear_RemovesAllActions()
        {
            // Arrange - Add 3 actions
            for (int i = 0; i < 3; i++)
            {
                _undoManager.RecordAction(new RemoveScriptAction(_testGameObject, typeof(Rigidbody)));
            }

            Assert.AreEqual(3, _undoManager.GetHistoryCount(), "Setup: Should have 3 actions");

            // Act
            _undoManager.Clear();

            // Assert
            Assert.AreEqual(
                0,
                _undoManager.GetHistoryCount(),
                "History should be empty after Clear()"
            );
            Assert.IsFalse(
                _undoManager.CanUndo(),
                "CanUndo should return false after Clear()"
            );
        }

        [Test]
        public void GetMostRecentActionDescription_ReturnsCorrectAction()
        {
            // Arrange
            var action1 = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));
            var action2 = new RemoveScriptAction(_testGameObject, typeof(Animator));

            _undoManager.RecordAction(action1);
            string descAfterFirst = _undoManager.GetMostRecentActionDescription();

            _undoManager.RecordAction(action2);
            string descAfterSecond = _undoManager.GetMostRecentActionDescription();

            // Assert
            Assert.AreEqual(
                action1.Description,
                descAfterFirst,
                "After recording action1, should return action1 description"
            );
            Assert.AreEqual(
                action2.Description,
                descAfterSecond,
                "After recording action2, should return action2 description"
            );
            Assert.AreNotEqual(
                descAfterFirst,
                descAfterSecond,
                "Descriptions should differ between actions"
            );
        }

        [Test]
        public void GetMostRecentActionDescription_EmptyHistory_ReturnsNull()
        {
            // Arrange - Empty history (no actions recorded)

            // Act
            string description = _undoManager.GetMostRecentActionDescription();

            // Assert
            Assert.IsNull(
                description,
                "GetMostRecentActionDescription should return null for empty history"
            );
        }

        [Test]
        public void RemoveScriptAction_Description_FormatsCorrectly()
        {
            // Arrange
            var action = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));

            // Act
            string description = action.Description;

            // Assert
            Assert.That(
                description,
                Contains.Substring("Rigidbody"),
                "Description should contain the component type name"
            );
            Assert.That(
                description,
                Contains.Substring("TestObject"),
                "Description should contain the GameObject name"
            );
            Assert.That(
                description,
                Contains.Substring("Removed"),
                "Description should start with 'Removed'"
            );
        }

        [Test]
        public void RemoveScriptAction_RollbackWithValidComponent_DestroyComponent()
        {
            // Arrange - Add a real Rigidbody component to the test object
            var rigidbody = _testGameObject.AddComponent<Rigidbody>();
            Assert.IsNotNull(
                _testGameObject.GetComponent<Rigidbody>(),
                "Setup: Rigidbody should be added to test object"
            );

            var action = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));

            // Act - Rollback should destroy the component
            action.Rollback();

            // Assert
            Assert.IsNull(
                _testGameObject.GetComponent<Rigidbody>(),
                "Rollback should destroy the Rigidbody component"
            );
        }

        [Test]
        public void RemoveScriptAction_RollbackWithNullGameObject_DoesNotCrash()
        {
            // Arrange
            var action = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));
            Object.DestroyImmediate(_testGameObject);
            _testGameObject = null;

            // Act - Should not throw exception
            Assert.DoesNotThrow(
                () => action.Rollback(),
                "Rollback should handle null/destroyed GameObject gracefully"
            );
        }

        [Test]
        public void RemoveScriptAction_RollbackWithMissingComponent_DoesNotCrash()
        {
            // Arrange - Create action for component that doesn't exist
            var action = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));

            // Ensure no Rigidbody exists
            var rigidbody = _testGameObject.GetComponent<Rigidbody>();
            Assert.IsNull(rigidbody, "Setup: Rigidbody should not exist on test object");

            // Act - Should not throw even though component doesn't exist
            Assert.DoesNotThrow(
                () => action.Rollback(),
                "Rollback should handle missing component gracefully"
            );
        }

        [Test]
        public void RemoveScriptAction_ConstructorWithNullGameObject_ThrowsArgumentNull()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new RemoveScriptAction(null, typeof(Rigidbody)),
                "Constructor should throw ArgumentNullException when targetObject is null"
            );
        }

        [Test]
        public void RemoveScriptAction_ConstructorWithNullScriptType_ThrowsArgumentNull()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new RemoveScriptAction(_testGameObject, null),
                "Constructor should throw ArgumentNullException when scriptType is null"
            );
        }

        [Test]
        public void UndoManager_RecordAndRollback_FullIntegration()
        {
            // Arrange - Add multiple components to test object
            var rigidbody = _testGameObject.AddComponent<Rigidbody>();
            var animator = _testGameObject.AddComponent<Animator>();

            Assert.IsNotNull(_testGameObject.GetComponent<Rigidbody>(), "Setup: Rigidbody should exist");
            Assert.IsNotNull(_testGameObject.GetComponent<Animator>(), "Setup: Animator should exist");

            // Record actions for undo
            var action1 = new RemoveScriptAction(_testGameObject, typeof(Rigidbody));
            var action2 = new RemoveScriptAction(_testGameObject, typeof(Animator));

            _undoManager.RecordAction(action1);
            _undoManager.RecordAction(action2);

            Assert.AreEqual(2, _undoManager.GetHistoryCount(), "Setup: Should have 2 recorded actions");

            // Act - Undo both actions
            _undoManager.UndoN(2);

            // Assert
            Assert.AreEqual(0, _undoManager.GetHistoryCount(), "All actions should be removed from history");
            Assert.IsNull(
                _testGameObject.GetComponent<Rigidbody>(),
                "Rigidbody should be destroyed after undo"
            );
            Assert.IsNull(
                _testGameObject.GetComponent<Animator>(),
                "Animator should be destroyed after undo"
            );
        }
    }
}
