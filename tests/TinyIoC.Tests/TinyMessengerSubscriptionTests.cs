using System;
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TinyIoC.Tests.TestData;
using TinyMessenger;

namespace TinyIoC.Tests
{
    [TestClass]
    public class TinyMessengerSubscriptionTests
    {
        #region Messages

        [TestMethod]
        public void TinyMessageBase_NullSender_Throws()
        {
            // Arrange
            object sender = null;

            // Act
            Action create = () => new TestMessage(sender);

            // Assert
            AssertHelper.ThrowsException<ArgumentNullException>(create);
        }

        [TestMethod]
        public void Sender_LiveSender_ReturnsSender()
        {
            // Arrange
            var message = new TestMessage(this);

            // Act
            var sender = message.Sender;

            // Assert
            Assert.AreSame(this, sender);
        }

        [TestMethod]
        public void Sender_CollectedSender_ReturnsNull()
        {
            // Arrange
            var message = CreateMessageWithOutOfScopeSender();

            // Act
            CollectGarbage();
            var sender = message.Sender;

            // Assert
            Assert.IsNull(sender);
        }

        [TestMethod]
        public void CancellableGenericTinyMessage_Content_ReturnsContent()
        {
            // Arrange
            var message = new CancellableGenericTinyMessage<string>(this, "Testing", () => { });

            // Act
            var content = message.Content;

            // Assert
            Assert.AreEqual("Testing", content);
        }

        [TestMethod]
        public void SubscriptionException_TypeAndReason_SetsMessage()
        {
            // Arrange
            var type = typeof(string);

            // Act
            var exception = new TinyMessengerSubscriptionException(type, "Testing");

            // Assert
            Assert.AreEqual("Unable to add subscription for System.String : Testing", exception.Message);
            Assert.IsNull(exception.InnerException);
        }

        [TestMethod]
        public void SubscriptionException_TypeReasonAndInnerException_SetsMessageAndInnerException()
        {
            // Arrange
            var inner = new Exception();

            // Act
            var exception = new TinyMessengerSubscriptionException(typeof(string), "Testing", inner);

            // Assert
            Assert.AreEqual("Unable to add subscription for System.String : Testing", exception.Message);
            Assert.AreSame(inner, exception.InnerException);
        }

        #endregion

        #region Weak subscriptions

        [TestMethod]
        public void Publish_WeakSubscription_DeliversMessage()
        {
            // Arrange
            var messenger = UtilityMethods.GetMessenger();
            TestMessage received = null;
            Action<TestMessage> deliveryAction = m => received = m;
            messenger.Subscribe(deliveryAction, false);
            var message = new TestMessage(this);

            // Act
            messenger.Publish(message);

            // Assert
            Assert.AreSame(message, received);
            GC.KeepAlive(deliveryAction);
        }

        [TestMethod]
        public void Publish_WeakSubscriptionWithFilter_DeliversOnlyMatchingMessages()
        {
            // Arrange
            var messenger = UtilityMethods.GetMessenger();
            var received = string.Empty;
            Action<GenericTinyMessage<string>> deliveryAction = m => received += m.Content;
            Func<GenericTinyMessage<string>, bool> messageFilter = m => m.Content != "skip";
            messenger.Subscribe(deliveryAction, messageFilter, false);

            // Act
            messenger.Publish(new GenericTinyMessage<string>(this, "skip"));
            messenger.Publish(new GenericTinyMessage<string>(this, "deliver"));

            // Assert
            Assert.AreEqual("deliver", received);
            GC.KeepAlive(deliveryAction);
            GC.KeepAlive(messageFilter);
        }

        [TestMethod]
        public void Publish_WeakSubscriptionDeliveryActionCollected_DoesNotDeliver()
        {
            // Arrange
            var messenger = UtilityMethods.GetMessenger();
            var counter = new Counter();
            SubscribeWithOutOfScopeDeliveryAction(messenger, counter);

            // Act
            CollectGarbage();
            messenger.Publish(new TestMessage(this));

            // Assert
            Assert.AreEqual(0, counter.Count);
        }

        [TestMethod]
        public void Publish_WeakSubscriptionFilterCollected_DoesNotDeliver()
        {
            // Arrange
            var messenger = UtilityMethods.GetMessenger();
            var counter = new Counter();
            Action<TestMessage> deliveryAction = m => counter.Count++;
            SubscribeWithOutOfScopeFilter(messenger, deliveryAction);

            // Act
            CollectGarbage();
            messenger.Publish(new TestMessage(this));

            // Assert
            Assert.AreEqual(0, counter.Count);
            GC.KeepAlive(deliveryAction);
        }

        [TestMethod]
        public void Deliver_WeakSubscriptionDeliveryActionCollected_DoesNotThrow()
        {
            // Arrange
            var proxy = new CapturingProxy();
            CaptureWeakSubscriptionWithOutOfScopeDeliveryAction(proxy);
            CollectGarbage();

            // Act
            var exception = Helpers.ExceptionHelper.Record(() => proxy.Subscription.Deliver(new TestMessage(this)));

            // Assert
            Assert.IsNotNull(proxy.Subscription);
            Assert.IsNull(exception);
        }

        [TestMethod]
        public void Unsubscribe_WeakSubscription_StopsDelivery()
        {
            // Arrange
            var messenger = UtilityMethods.GetMessenger();
            var counter = new Counter();
            Action<TestMessage> deliveryAction = m => counter.Count++;
            var token = messenger.Subscribe(deliveryAction, false);

            // Act
            messenger.Unsubscribe<TestMessage>(token);
            messenger.Publish(new TestMessage(this));

            // Assert
            Assert.AreEqual(0, counter.Count);
            GC.KeepAlive(deliveryAction);
        }

        #endregion

        #region Message type checks

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ShouldAttemptDelivery_WrongMessageType_ReturnsFalse(bool useStrongReferences)
        {
            // Arrange
            var messenger = UtilityMethods.GetMessenger();
            var proxy = new CapturingProxy();
            Action<TestMessage> deliveryAction = m => { };
            messenger.Subscribe(deliveryAction, useStrongReferences, proxy);
            messenger.Publish(new TestMessage(this));

            // Act
            var shouldAttempt = proxy.Subscription.ShouldAttemptDelivery(new GenericTinyMessage<string>(this, "Testing"));

            // Assert
            Assert.IsFalse(shouldAttempt);
            GC.KeepAlive(deliveryAction);
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void Deliver_WrongMessageType_Throws(bool useStrongReferences)
        {
            // Arrange
            var messenger = UtilityMethods.GetMessenger();
            var proxy = new CapturingProxy();
            Action<TestMessage> deliveryAction = m => { };
            messenger.Subscribe(deliveryAction, useStrongReferences, proxy);
            messenger.Publish(new TestMessage(this));

            // Act
            Action deliver = () => proxy.Subscription.Deliver(new GenericTinyMessage<string>(this, "Testing"));

            // Assert
            AssertHelper.ThrowsException<ArgumentException>(deliver);
            GC.KeepAlive(deliveryAction);
        }

        #endregion

        #region Unsubscribing

        [TestMethod]
        public void Unsubscribe_NoSubscriptionsForMessageType_DoesNotThrow()
        {
            // Arrange
            var messenger = UtilityMethods.GetMessenger();
            var token = new TinyMessageSubscriptionToken(messenger, typeof(TestMessage));

            // Act
            var exception = Helpers.ExceptionHelper.Record(() => messenger.Unsubscribe<TestMessage>(token));

            // Assert
            Assert.IsNull(exception);
        }

        [TestMethod]
        public void Unsubscribe_OneOfTwoSubscriptions_KeepsTheOther()
        {
            // Arrange
            var messenger = UtilityMethods.GetMessenger();
            var removed = new Counter();
            var kept = new Counter();
            var token = messenger.Subscribe<TestMessage>(m => removed.Count++);
            messenger.Subscribe<TestMessage>(m => kept.Count++);

            // Act
            messenger.Unsubscribe<TestMessage>(token);
            messenger.Publish(new TestMessage(this));

            // Assert
            Assert.AreEqual(0, removed.Count);
            Assert.AreEqual(1, kept.Count);
        }

        [TestMethod]
        public void SubscriptionToken_Disposed_StopsDelivery()
        {
            // Arrange
            var messenger = UtilityMethods.GetMessenger();
            var counter = new Counter();
            var token = messenger.Subscribe<TestMessage>(m => counter.Count++);

            // Act
            token.Dispose();
            messenger.Publish(new TestMessage(this));

            // Assert
            Assert.AreEqual(0, counter.Count);
        }

        #endregion

        [TestMethod]
        public void Publish_FirstSubscriberThrows_StillDeliversToTheNext()
        {
            // Arrange
            var messenger = UtilityMethods.GetMessenger();
            var counter = new Counter();
            messenger.Subscribe<TestMessage>(m => { throw new InvalidTimeZoneException(); });
            messenger.Subscribe<TestMessage>(m => counter.Count++);

            // Act
            messenger.Publish(new TestMessage(this));

            // Assert
            Assert.AreEqual(1, counter.Count);
        }

        // Created in their own methods so that no local variable keeps the target alive

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static TestMessage CreateMessageWithOutOfScopeSender()
        {
            return new TestMessage(new object());
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void SubscribeWithOutOfScopeDeliveryAction(ITinyMessengerHub messenger, Counter counter)
        {
            messenger.Subscribe<TestMessage>(m => counter.Count++, false);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void SubscribeWithOutOfScopeFilter(ITinyMessengerHub messenger, Action<TestMessage> deliveryAction)
        {
            var allow = true;
            messenger.Subscribe(deliveryAction, m => allow, false);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CaptureWeakSubscriptionWithOutOfScopeDeliveryAction(CapturingProxy proxy)
        {
            var messenger = UtilityMethods.GetMessenger();
            var counter = new Counter();
            Action<TestMessage> deliveryAction = m => counter.Count++;
            messenger.Subscribe(deliveryAction, false, proxy);
            messenger.Publish(new TestMessage(messenger));
            GC.KeepAlive(deliveryAction);
        }

        private static void CollectGarbage()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        private class Counter
        {
            public int Count { get; set; }
        }

        private class CapturingProxy : ITinyMessageProxy
        {
            public ITinyMessageSubscription Subscription { get; private set; }

            public void Deliver(ITinyMessage message, ITinyMessageSubscription subscription)
            {
                Subscription = subscription;
            }
        }
    }
}
