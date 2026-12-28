using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TinyIoC.Tests.Fakes;
using TinyIoC.Tests.TestData;
using TinyIoC.Tests.TestData.BasicClasses;

namespace TinyIoC.Tests
{
    [TestClass]
    public class TinyIoCRegisterOptionsTests
    {
        #region Validation

        [TestMethod]
        public void Register_InterfaceAsImplementationOfClass_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            Action register = () => container.Register(typeof(object), typeof(ITestInterface));

            // Assert
            AssertHelper.ThrowsException<TinyIoCRegistrationTypeException>(register);
        }

        [TestMethod]
        public void Register_UnrelatedImplementationOfClass_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            Action register = () => container.Register(typeof(TestClassDefaultCtor), typeof(TestClass2));

            // Assert
            AssertHelper.ThrowsException<TinyIoCRegistrationTypeException>(register);
        }

        [TestMethod]
        public void Register_UnrelatedImplementationOfInterface_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            Action register = () => container.Register(typeof(ITestInterface), typeof(TestClass2));

            // Assert
            AssertHelper.ThrowsException<TinyIoCRegistrationTypeException>(register);
        }

        [TestMethod]
        public void Register_InstanceOfUnrelatedImplementation_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            Action register = () => container.Register(typeof(ITestInterface), typeof(TestClass2), new TestClass2());

            // Assert
            AssertHelper.ThrowsException<TinyIoCRegistrationTypeException>(register);
        }

        [TestMethod]
        public void Register_NonGenericNullFactory_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            Func<TinyIoCContainer, NamedParameterOverloads, object> factory = null;

            // Act
            Action register = () => container.Register(typeof(ITestInterface), factory);

            // Assert
            AssertHelper.ThrowsException<ArgumentNullException>(register);
        }

        [TestMethod]
        public void Register_NamedNullFactory_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            Func<TinyIoCContainer, NamedParameterOverloads, ITestInterface> factory = null;

            // Act
            Action register = () => container.Register<ITestInterface>(factory, "Testing");

            // Assert
            AssertHelper.ThrowsException<ArgumentNullException>(register);
        }

        [TestMethod]
        public void RegisterOptions_RegistrationRemoved_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var options = container.Register<ITestInterface, TestClassDefaultCtor>();
            container.Unregister<ITestInterface>();

            // Act / Assert
            AssertHelper.ThrowsException<TinyIoCRegistrationException>(() => options.AsSingleton());
            AssertHelper.ThrowsException<TinyIoCRegistrationException>(() => options.AsMultiInstance());
            AssertHelper.ThrowsException<TinyIoCRegistrationException>(() => options.WithWeakReference());
            AssertHelper.ThrowsException<TinyIoCRegistrationException>(() => options.WithStrongReference());
            AssertHelper.ThrowsException<TinyIoCConstructorResolutionException>(() => options.UsingConstructor(() => new TestClassDefaultCtor()));
            AssertHelper.ThrowsException<TinyIoCRegistrationException>(() => TinyIoCContainer.RegisterOptions.ToCustomLifetimeManager(options, new FakeLifetimeProvider(), "Testing"));
        }

        #endregion

        #region Constructor selection

        [TestMethod]
        public void UsingConstructor_NullExpression_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var options = container.Register<TestClassDefaultCtor>();

            // Act
            Action usingConstructor = () => options.UsingConstructor<TestClassDefaultCtor>(null);

            // Assert
            AssertHelper.ThrowsException<TinyIoCConstructorResolutionException>(usingConstructor);
        }

        [TestMethod]
        public void UsingConstructor_ExpressionIsNotConstructorCall_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var options = container.Register<TestClassDefaultCtor>();
            var instance = new TestClassDefaultCtor();

            // Act
            Action usingConstructor = () => options.UsingConstructor(() => instance);

            // Assert
            AssertHelper.ThrowsException<TinyIoCConstructorResolutionException>(usingConstructor);
        }

        [TestMethod]
        public void UsingConstructor_StructWithoutConstructor_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var options = container.Register<IMarker, MarkerClass>();

            // Act
            Action usingConstructor = () => options.UsingConstructor(() => new MarkerStruct());

            // Assert
            AssertHelper.ThrowsException<TinyIoCConstructorResolutionException>(usingConstructor);
        }

        #endregion

        #region Instances

        [TestMethod]
        public void AsMultiInstance_WeakReferencedInstance_ResolvesNewInstances()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var instance = new TestClassDefaultCtor();
            container.Register(instance).WithWeakReference().AsMultiInstance();

            // Act
            var first = container.Resolve<TestClassDefaultCtor>();
            var second = container.Resolve<TestClassDefaultCtor>();

            // Assert
            Assert.AreNotSame(instance, first);
            Assert.AreNotSame(first, second);
            GC.KeepAlive(instance);
        }

        [TestMethod]
        public void WithWeakReference_WeakReferencedInstance_StillResolvesInstance()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var instance = new TestClassDefaultCtor();
            container.Register(instance).WithWeakReference().WithWeakReference();

            // Act
            var result = container.Resolve<TestClassDefaultCtor>();

            // Assert
            Assert.AreSame(instance, result);
        }

        [TestMethod]
        public void WithStrongReference_WeakReferencedInstance_KeepsInstanceAlive()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            RegisterWeakThenStrongInstance(container);

            // Act
            CollectGarbage();
            var result = container.Resolve<TestClassDefaultCtor>();

            // Assert
            Assert.AreEqual("Testing", result.Prop1);
        }

        [TestMethod]
        public void WithStrongReference_CollectedWeakReferencedInstance_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var options = RegisterWeakInstance(container);
            CollectGarbage();

            // Act
            Action withStrongReference = () => options.WithStrongReference();

            // Assert
            AssertHelper.ThrowsException<TinyIoCWeakReferenceException>(withStrongReference);
        }

        [TestMethod]
        public void Resolve_CollectedWeakReferencedInstance_ThrowsWithWeakReferenceInnerException()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            RegisterWeakInstance(container);
            CollectGarbage();

            // Act
            var exception = AssertHelper.ThrowsException<TinyIoCResolutionException>(() => container.Resolve<TestClassDefaultCtor>());

            // Assert
            Assert.IsInstanceOfType(exception.InnerException, typeof(TinyIoCWeakReferenceException));
        }

        [TestMethod]
        public void CanResolve_WeakReferencedInstance_ReturnsTrue()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var instance = new TestClassDefaultCtor();
            container.Register(instance).WithWeakReference();

            // Act
            var canResolve = container.CanResolve<TestClassDefaultCtor>();

            // Assert
            Assert.IsTrue(canResolve);
            GC.KeepAlive(instance);
        }

        [TestMethod]
        public void Dispose_WeakReferencedDisposableInstance_DisposesInstance()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var instance = new DisposableClass();
            container.Register(instance).WithWeakReference();
            var disposeCountBefore = instance.DisposeCount; // Switching to a weak reference already disposes it once

            // Act
            container.Dispose();

            // Assert
            Assert.AreEqual(disposeCountBefore + 1, instance.DisposeCount);
        }

        [TestMethod]
        public void Dispose_WeakReferencedNonDisposableInstance_DoesNotThrow()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var instance = new TestClassDefaultCtor();
            container.Register(instance).WithWeakReference();

            // Act
            var exception = Helpers.ExceptionHelper.Record(() => container.Dispose());

            // Assert
            Assert.IsNull(exception);
            GC.KeepAlive(instance);
        }

        #endregion

        #region Factories

        [TestMethod]
        public void WithWeakReference_LiveFactory_ResolvesUsingFactory()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var instance = new TestClassDefaultCtor();
            Func<TinyIoCContainer, NamedParameterOverloads, object> factory = (c, p) => instance;
            container.Register(typeof(TestClassDefaultCtor), factory).WithWeakReference().WithWeakReference();

            // Act
            var canResolve = container.CanResolve<TestClassDefaultCtor>();
            var result = container.Resolve<TestClassDefaultCtor>();

            // Assert
            Assert.IsTrue(canResolve);
            Assert.AreSame(instance, result);
            GC.KeepAlive(factory);
        }

        [TestMethod]
        public void Resolve_WeakReferencedFactoryThrows_WrapsException()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var expected = new InvalidTimeZoneException();
            Func<TinyIoCContainer, NamedParameterOverloads, object> factory = (c, p) => { throw expected; };
            container.Register(typeof(TestClassDefaultCtor), factory).WithWeakReference();

            // Act
            var exception = AssertHelper.ThrowsException<TinyIoCResolutionException>(() => container.Resolve<TestClassDefaultCtor>());

            // Assert
            Assert.AreSame(expected, exception.InnerException);
            GC.KeepAlive(factory);
        }

        [TestMethod]
        public void WithStrongReference_WeakReferencedFactory_KeepsFactoryAlive()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            RegisterWeakThenStrongFactory(container);

            // Act
            CollectGarbage();
            var result = container.Resolve<TestClassDefaultCtor>();

            // Assert
            Assert.AreEqual("Testing", result.Prop1);
        }

        [TestMethod]
        public void WithStrongReference_CollectedWeakReferencedFactory_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var options = RegisterWeakFactory(container);
            CollectGarbage();

            // Act
            Action withStrongReference = () => options.WithStrongReference();

            // Assert
            AssertHelper.ThrowsException<TinyIoCWeakReferenceException>(withStrongReference);
        }

        [TestMethod]
        public void Resolve_SingletonFactoryThrows_WrapsException()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var expected = new InvalidTimeZoneException();
            container.Register<ITestInterface>((c, p) => { throw expected; }).AsSingleton();

            // Act
            var exception = AssertHelper.ThrowsException<TinyIoCResolutionException>(() => container.Resolve<ITestInterface>());

            // Assert
            Assert.AreSame(expected, exception.InnerException);
        }

        [TestMethod]
        public void Dispose_ResolvedSingletonFactory_DisposesInstanceOnce()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register((c, p) => new DisposableClass()).AsSingleton();
            var instance = container.Resolve<DisposableClass>();

            // Act
            container.Dispose();
            container.Dispose();

            // Assert
            Assert.AreEqual(1, instance.DisposeCount);
        }

        [TestMethod]
        public void Dispose_UnresolvedSingletonFactory_DoesNotCallFactory()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var factoryCalls = 0;
            container.Register((c, p) => { factoryCalls++; return new DisposableClass(); }).AsSingleton();

            // Act
            container.Dispose();

            // Assert
            Assert.AreEqual(0, factoryCalls);
        }

        #endregion

        #region Singletons

        [TestMethod]
        public void Dispose_ResolvedSingleton_DisposesInstanceOnce()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register<DisposableClass>().AsSingleton();
            var instance = container.Resolve<DisposableClass>();

            // Act
            container.Dispose();
            container.Dispose();

            // Assert
            Assert.AreEqual(1, instance.DisposeCount);
        }

        [TestMethod]
        public void Dispose_ResolvedMultiInstance_DoesNotDisposeInstance()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register<DisposableClass>().AsMultiInstance();
            var instance = container.Resolve<DisposableClass>();

            // Act
            container.Dispose();

            // Assert
            Assert.AreEqual(0, instance.DisposeCount);
        }

        [TestMethod]
        public void Register_ExistingResolvedSingleton_DisposesReplacedInstance()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register<DisposableClass>().AsSingleton();
            var replaced = container.Resolve<DisposableClass>();

            // Act
            container.Register<DisposableClass>().AsSingleton();
            var current = container.Resolve<DisposableClass>();

            // Assert
            Assert.AreEqual(1, replaced.DisposeCount);
            Assert.AreNotSame(replaced, current);
        }

        #endregion

        #region Custom lifetimes

        [TestMethod]
        public void ToCustomLifetimeManager_InstanceRegistration_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var options = container.Register(new TestClassDefaultCtor());

            // Act
            Action toCustomLifetime = () => TinyIoCContainer.RegisterOptions.ToCustomLifetimeManager(options, new FakeLifetimeProvider(), "Testing");

            // Assert
            AssertHelper.ThrowsException<TinyIoCRegistrationException>(toCustomLifetime);
        }

        [TestMethod]
        public void ToCustomLifetimeManager_MultiInstanceRegistration_ResolvesFromProvider()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var provider = new FakeLifetimeProvider();
            var options = container.Register<TestClassDefaultCtor>();
            TinyIoCContainer.RegisterOptions.ToCustomLifetimeManager(options, provider, "Testing");

            // Act
            var first = container.Resolve<TestClassDefaultCtor>();
            var second = container.Resolve<TestClassDefaultCtor>();

            // Assert
            Assert.AreSame(first, second);
            Assert.AreSame(provider.TheObject, first);
        }

        [TestMethod]
        public void ToCustomLifetimeManager_ExistingCustomLifetime_ReleasesOldProviderAndUsesNewOne()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var oldProvider = new FakeLifetimeProvider();
            var newProvider = new FakeLifetimeProvider();
            var options = container.Register<ITestInterface, TestClassDefaultCtor>();
            options = TinyIoCContainer.RegisterOptions.ToCustomLifetimeManager(options, oldProvider, "Testing");
            container.Resolve<ITestInterface>();

            // Act
            TinyIoCContainer.RegisterOptions.ToCustomLifetimeManager(options, newProvider, "Testing");
            var result = container.Resolve<ITestInterface>();

            // Assert
            Assert.IsNull(oldProvider.TheObject);
            Assert.AreSame(newProvider.TheObject, result);
        }

        [TestMethod]
        public void AsMultiInstance_CustomLifetime_ReleasesProviderAndResolvesNewInstances()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var provider = new FakeLifetimeProvider();
            var options = container.Register<ITestInterface, TestClassDefaultCtor>();
            options = TinyIoCContainer.RegisterOptions.ToCustomLifetimeManager(options, provider, "Testing");
            container.Resolve<ITestInterface>();

            // Act
            options.AsMultiInstance();
            var first = container.Resolve<ITestInterface>();
            var second = container.Resolve<ITestInterface>();

            // Assert
            Assert.IsNull(provider.TheObject);
            Assert.AreNotSame(first, second);
        }

        [TestMethod]
        public void CanResolve_CustomLifetime_ReturnsTrue()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var options = container.Register<ITestInterface, TestClassDefaultCtor>();
            TinyIoCContainer.RegisterOptions.ToCustomLifetimeManager(options, new FakeLifetimeProvider(), "Testing");

            // Act
            var canResolve = container.CanResolve<ITestInterface>();

            // Assert
            Assert.IsTrue(canResolve);
        }

        [TestMethod]
        public void Resolve_CustomLifetimeInParentContainer_SharesInstanceWithChild()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var options = container.Register<ITestInterface, TestClassDefaultCtor>();
            TinyIoCContainer.RegisterOptions.ToCustomLifetimeManager(options, new FakeLifetimeProvider(), "Testing");
            var child = container.GetChildContainer();

            // Act
            var fromChild = child.Resolve<ITestInterface>();
            var fromParent = container.Resolve<ITestInterface>();

            // Assert
            Assert.AreSame(fromParent, fromChild);
        }

        [TestMethod]
        public void ToCustomLifetimeManager_MultiRegisterOptions_ResolvesFromProvider()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var provider = new FakeLifetimeProvider();
            var options = container.RegisterMultiple<ITestInterface>(new[] { typeof(TestClassDefaultCtor) });

            // Act
            var result = TinyIoCContainer.MultiRegisterOptions.ToCustomLifetimeManager(options, provider, "Testing");
            var resolved = container.ResolveAll<ITestInterface>().Single();

            // Assert
            Assert.AreSame(options, result);
            Assert.AreSame(provider.TheObject, resolved);
        }

        [TestMethod]
        public void ToCustomLifetimeManager_MultiRegisterOptionsInvalidArguments_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var provider = new FakeLifetimeProvider();
            var options = container.RegisterMultiple<ITestInterface>(new[] { typeof(TestClassDefaultCtor) });

            // Act / Assert
            AssertHelper.ThrowsException<ArgumentNullException>(() => TinyIoCContainer.MultiRegisterOptions.ToCustomLifetimeManager(null, provider, "Testing"));
            AssertHelper.ThrowsException<ArgumentNullException>(() => TinyIoCContainer.MultiRegisterOptions.ToCustomLifetimeManager(options, null, "Testing"));
            AssertHelper.ThrowsException<ArgumentException>(() => TinyIoCContainer.MultiRegisterOptions.ToCustomLifetimeManager(options, provider, string.Empty));
        }

        #endregion

        #region Type registrations

        [TestMethod]
        public void TypeRegistrationEquals_SameTypeAndName_ReturnsTrue()
        {
            // Arrange
            var first = new TinyIoCContainer.TypeRegistration(typeof(string), "Testing");
            var second = new TinyIoCContainer.TypeRegistration(typeof(string), "Testing");

            // Act
            var equal = first.Equals(second);

            // Assert
            Assert.IsTrue(equal);
            Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
        }

        [TestMethod]
        public void TypeRegistrationEquals_DifferentTypeNameOrObject_ReturnsFalse()
        {
            // Arrange
            var registration = new TinyIoCContainer.TypeRegistration(typeof(string), "Testing");

            // Act
            var equalsOtherType = registration.Equals(new TinyIoCContainer.TypeRegistration(typeof(int), "Testing"));
            var equalsOtherName = registration.Equals(new TinyIoCContainer.TypeRegistration(typeof(string), "testing"));
            var equalsOtherObject = registration.Equals(new object());

            // Assert
            Assert.IsFalse(equalsOtherType);
            Assert.IsFalse(equalsOtherName);
            Assert.IsFalse(equalsOtherObject);
        }

        #endregion

        // Created in their own methods so that no local variable keeps the target alive

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static TinyIoCContainer.RegisterOptions RegisterWeakInstance(TinyIoCContainer container)
        {
            return container.Register(new TestClassDefaultCtor { Prop1 = "Testing" }).WithWeakReference();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterWeakThenStrongInstance(TinyIoCContainer container)
        {
            var instance = new TestClassDefaultCtor { Prop1 = "Testing" };
            container.Register(instance).WithWeakReference().WithStrongReference();
            GC.KeepAlive(instance);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static TinyIoCContainer.RegisterOptions RegisterWeakFactory(TinyIoCContainer container)
        {
            var source = new TestClassDefaultCtor { Prop1 = "Testing" };
            return container.Register<TestClassDefaultCtor>((c, p) => source).WithWeakReference();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterWeakThenStrongFactory(TinyIoCContainer container)
        {
            var source = new TestClassDefaultCtor { Prop1 = "Testing" };
            Func<TinyIoCContainer, NamedParameterOverloads, object> factory = (c, p) => source;
            container.Register(typeof(TestClassDefaultCtor), factory).WithWeakReference().WithStrongReference();
            GC.KeepAlive(factory);
        }

        private static void CollectGarbage()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        private interface IMarker
        {
        }

        private class MarkerClass : IMarker
        {
        }

        private struct MarkerStruct : IMarker
        {
        }

        private class DisposableClass : IDisposable
        {
            public int DisposeCount { get; private set; }

            public void Dispose()
            {
                DisposeCount++;
            }
        }
    }
}
