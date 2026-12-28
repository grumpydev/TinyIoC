using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TinyIoC.Tests.TestData;
using TinyIoC.Tests.TestData.BasicClasses;

namespace TinyIoC.Tests
{
    [TestClass]
    public class TinyIoCResolveTests
    {
        #region CanResolve

        [TestMethod]
        public void CanResolve_NullParameters_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            NamedParameterOverloads parameters = null;

            // Act
            Action canResolve = () => container.CanResolve(typeof(TestClassDefaultCtor), parameters);

            // Assert
            AssertHelper.ThrowsException<ArgumentNullException>(canResolve);
        }

        [TestMethod]
        public void CanResolve_NameNotFoundWithInstanceRegisteredUnnamed_ReturnsTrueWithFallback()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register<ITestInterface>(new TestClassDefaultCtor());

            // Act
            var canResolve = container.CanResolve<ITestInterface>("Missing", ResolveOptions.FailUnregisteredOnly);

            // Assert
            Assert.IsTrue(canResolve);
        }

        [TestMethod]
        public void CanResolve_NameNotFoundAndNothingRegistered_ReturnsFalseWithFallback()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            var canResolve = container.CanResolve<ITestInterface>("Missing", ResolveOptions.FailUnregisteredOnly);

            // Assert
            Assert.IsFalse(canResolve);
        }

        [TestMethod]
        public void CanResolve_UnregisteredWithoutAttemptResolve_AsksParentContainer()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register<ITestInterface, TestClassDefaultCtor>();
            var child = container.GetChildContainer();

            // Act
            var canResolveRegistered = child.CanResolve<ITestInterface>(ResolveOptions.FailUnregisteredAndNameNotFound);
            var canResolveUnregistered = child.CanResolve<ITestInterface2>(ResolveOptions.FailUnregisteredAndNameNotFound);

            // Assert
            Assert.IsTrue(canResolveRegistered);
            Assert.IsFalse(canResolveUnregistered);
        }

        [TestMethod]
        public void CanResolve_LazyFactoryAlreadyResolved_ReturnsTrue()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Resolve<Func<ITestInterface>>();

            // Act
            var canResolve = container.CanResolve<Func<ITestInterface>>();

            // Assert
            Assert.IsTrue(canResolve);
        }

        [TestMethod]
        public void CanResolve_ConstructorWithPrimitiveParameter_ReturnsFalseUnlessParameterIsSupplied()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var parameters = new NamedParameterOverloads { { "stringProperty", "Testing" }, { "intProperty", 22 } };

            // Act
            var withoutParameters = container.CanResolve<TestClassWithParameters>();
            var withParameters = container.CanResolve<TestClassWithParameters>(parameters);

            // Assert
            Assert.IsFalse(withoutParameters);
            Assert.IsTrue(withParameters);
        }

        #endregion

        #region Exceptions

        [TestMethod]
        public void Resolve_RegisteredTypeInParentThrows_WrapsException()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var expected = new InvalidTimeZoneException();
            container.Register<ITestInterface>((c, p) => { throw expected; }).AsSingleton();
            var child = container.GetChildContainer();

            // Act
            var exception = AssertHelper.ThrowsException<TinyIoCResolutionException>(() => child.Resolve<ITestInterface>());

            // Assert
            Assert.AreSame(expected, exception.InnerException);
        }

        [TestMethod]
        public void Resolve_RegisteredTypeInParentWithMissingDependency_ThrowsResolutionException()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register<ITestInterface2, TestClassWithInterfaceDependency>().AsMultiInstance();
            var child = container.GetChildContainer();

            // Act
            var exception = AssertHelper.ThrowsException<TinyIoCResolutionException>(() => child.Resolve<ITestInterface2>());

            // Assert
            StringAssert.Contains(exception.Message, typeof(ITestInterface2).FullName);
        }

        [TestMethod]
        public void Resolve_UnnamedFallbackThrows_WrapsException()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var expected = new InvalidTimeZoneException();
            container.Register<ITestInterface>((c, p) => { throw expected; }).AsSingleton();

            // Act
            var exception = AssertHelper.ThrowsException<TinyIoCResolutionException>(() => container.Resolve<ITestInterface>("Missing", ResolveOptions.FailUnregisteredOnly));

            // Assert
            Assert.AreSame(expected, exception.InnerException);
        }

        [TestMethod]
        public void Resolve_NameNotFoundAndNothingRegistered_ThrowsWithFallback()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            Action resolve = () => container.Resolve<ITestInterface>("Missing", ResolveOptions.FailUnregisteredOnly);

            // Assert
            AssertHelper.ThrowsException<TinyIoCResolutionException>(resolve);
        }

        [TestMethod]
        public void Resolve_EnumerableOfValueTypeDependency_WrapsException()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            var exception = AssertHelper.ThrowsException<TinyIoCResolutionException>(() => container.Resolve<ClassWithEnumerableOfInt>());

            // Assert
            Assert.IsInstanceOfType(exception.InnerException, typeof(ArgumentException));
        }

        #endregion

        #region Lazy factories

        [TestMethod]
        public void Resolve_LazyFactoryTwice_ReturnsSameFactory()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            var first = container.Resolve<Func<TestClassDefaultCtor>>();
            var second = container.Resolve<Func<TestClassDefaultCtor>>();

            // Assert
            Assert.AreSame(first, second);
        }

        [TestMethod]
        public void Resolve_FuncWithUnsupportedParameters_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            Action resolveOneParameter = () => container.Resolve<Func<int, TestClassDefaultCtor>>();
            Action resolveWrongFirst = () => container.Resolve<Func<int, IDictionary<string, object>, TestClassDefaultCtor>>();
            Action resolveWrongSecond = () => container.Resolve<Func<string, int, TestClassDefaultCtor>>();

            // Assert
            AssertHelper.ThrowsException<TinyIoCResolutionException>(resolveOneParameter);
            AssertHelper.ThrowsException<TinyIoCResolutionException>(resolveWrongFirst);
            AssertHelper.ThrowsException<TinyIoCResolutionException>(resolveWrongSecond);
        }

        #endregion

        #region ResolveAll

        [TestMethod]
        public void ResolveAll_NonGenericWithoutIncludeUnnamed_ReturnsNamedAndUnnamedRegistrations()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register<ITestInterface, TestClassDefaultCtor>();
            container.Register<ITestInterface, TestClassDefaultCtor>("Named");

            // Act
            var result = container.ResolveAll(typeof(ITestInterface));

            // Assert
            Assert.AreEqual(2, result.Count());
        }

        #endregion

        #region Singletons

        [TestMethod]
        public void Resolve_SingletonFromManyThreads_ConstructsOneInstance()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register<ISlowClass, SlowClass>().AsSingleton();

            // Act
            var results = ResolveFromManyThreads(() => container.Resolve<ISlowClass>());

            // Assert
            Assert.AreEqual(1, results.Distinct().Count());
        }

        [TestMethod]
        public void Resolve_SingletonDelegateFactoryFromManyThreads_CallsFactoryOnce()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var factoryCalls = 0;
            container.Register<ISlowClass>((c, p) =>
            {
                Interlocked.Increment(ref factoryCalls);
                return new SlowClass();
            }).AsSingleton();

            // Act
            var results = ResolveFromManyThreads(() => container.Resolve<ISlowClass>());

            // Assert
            Assert.AreEqual(1, factoryCalls);
            Assert.AreEqual(1, results.Distinct().Count());
        }

        [TestMethod]
        public void Resolve_SameImplementationRegisteredWithTwoNames_ReturnsInstancePerName()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register<ITestInterface, TestClassDefaultCtor>("One");
            container.Register<ITestInterface, TestClassDefaultCtor>("Two");

            // Act
            var one = container.Resolve<ITestInterface>("One");
            var oneAgain = container.Resolve<ITestInterface>("One");
            var two = container.Resolve<ITestInterface>("Two");

            // Assert
            Assert.AreSame(one, oneAgain);
            Assert.AreNotSame(one, two);
        }

        #endregion

        #region Child containers

        [TestMethod]
        public void Resolve_TypeRegisteredInGrandparent_ReturnsGrandparentInstance()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register<ITestInterface, TestClassDefaultCtor>();
            var grandchild = container.GetChildContainer().GetChildContainer();

            // Act
            var fromGrandchild = grandchild.Resolve<ITestInterface>();
            var fromContainer = container.Resolve<ITestInterface>();

            // Assert
            Assert.AreSame(fromContainer, fromGrandchild);
        }

        [TestMethod]
        public void Dispose_ChildContainer_DoesNotDisposeParentSingletons()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register<DisposableClass>().AsSingleton();
            var child = container.GetChildContainer();
            var instance = child.Resolve<DisposableClass>();

            // Act
            child.Dispose();

            // Assert
            Assert.IsFalse(instance.IsDisposed);
        }

        #endregion

        #region Open generics

        [TestMethod]
        public void Register_OpenGenericInterfaceNotImplemented_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            Action register = () => container.Register(typeof(IThing<>), typeof(List<>));

            // Assert
            AssertHelper.ThrowsException<TinyIoCRegistrationTypeException>(register);
        }

        [TestMethod]
        public void Register_OpenGenericAbstractClassNotInherited_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            Action register = () => container.Register(typeof(AbstractThing<>), typeof(DefaultThing<>));

            // Assert
            AssertHelper.ThrowsException<TinyIoCRegistrationTypeException>(register);
        }

        [TestMethod]
        public void Resolve_OpenGenericRegisteredAsMultiInstance_ReturnsNewInstanceOfEachClosedType()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IThing<>), typeof(DefaultThing<>)).AsMultiInstance();

            // Act
            var objectThing = container.Resolve<IThing<object>>();
            var otherObjectThing = container.Resolve<IThing<object>>();
            var intThing = container.Resolve<IThing<int>>();

            // Assert
            Assert.AreNotSame(objectThing, otherObjectThing);
            Assert.IsInstanceOfType(objectThing, typeof(DefaultThing<object>));
            Assert.IsInstanceOfType(intThing, typeof(DefaultThing<int>));
        }

        [TestMethod]
        public void Resolve_OpenGenericRegisteredAsSingleton_ReturnsSameInstanceForSameClosedType()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IThing<>), typeof(DefaultThing<>)).AsSingleton();

            // Act
            var first = container.Resolve<IThing<object>>();
            var second = container.Resolve<IThing<object>>();

            // Assert
            Assert.AreSame(first, second);
        }

        [TestMethod]
        public void Resolve_ClosedGenericRegisteredBesideOpenGeneric_UsesClosedRegistration()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var intThing = new DefaultThing<int>();
            container.Register(typeof(IThing<>), typeof(DefaultThing<>));
            container.Register<IThing<int>>(intThing);

            // Act
            var closed = container.Resolve<IThing<int>>();
            var open = container.Resolve<IThing<object>>();

            // Assert
            Assert.AreSame(intThing, closed);
            Assert.IsInstanceOfType(open, typeof(DefaultThing<object>));
        }

        [TestMethod]
        public void Resolve_NamedOpenGenericRegistration_ResolvesByName()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IThing<>), typeof(DefaultThing<>), "Named");

            // Act
            var canResolveNamed = container.CanResolve<IThing<object>>("Named");
            var canResolveUnnamed = container.CanResolve<IThing<object>>();
            var result = container.Resolve<IThing<object>>("Named");

            // Assert
            Assert.IsTrue(canResolveNamed);
            Assert.IsFalse(canResolveUnnamed);
            Assert.IsInstanceOfType(result, typeof(DefaultThing<object>));
        }

        [TestMethod]
        public void Resolve_SingletonOpenGenericWithParameters_ThrowsArgumentExceptionAsInnerException()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IThing<>), typeof(DefaultThing<>));
            var parameters = new NamedParameterOverloads { { "name", "value" } };

            // Act
            var exception = AssertHelper.ThrowsException<TinyIoCResolutionException>(() => container.Resolve<IThing<object>>(parameters));

            // Assert
            Assert.IsInstanceOfType(exception.InnerException, typeof(ArgumentException));
        }

        [TestMethod]
        public void Resolve_OpenGenericWithMissingDependency_ThrowsResolutionException()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IThing<>), typeof(ThingWithDependency<>));

            // Act
            var exception = AssertHelper.ThrowsException<TinyIoCResolutionException>(() => container.Resolve<IThing<object>>());

            // Assert
            StringAssert.Contains(exception.Message, typeof(ThingWithDependency<object>).FullName);
        }

        [TestMethod]
        public void Resolve_OpenGenericClassRegisteredWithoutInterface_ReturnsNewInstances()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(DefaultThing<>));

            // Act
            var first = container.Resolve<DefaultThing<object>>();
            var second = container.Resolve<DefaultThing<object>>();

            // Assert
            Assert.AreNotSame(first, second);
        }

        [TestMethod]
        public void Resolve_OpenGenericImplementationOfNonGenericInterface_Throws()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(ITestInterface), typeof(GenericClassWithInterface<,>));

            // Act
            Action resolve = () => container.Resolve<ITestInterface>();

            // Assert
            AssertHelper.ThrowsException<TinyIoCResolutionException>(resolve);
        }

        [TestMethod]
        public void Resolve_OpenGenericRegisteredInGrandparent_ReturnsInstance()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IThing<>), typeof(DefaultThing<>));
            var grandchild = container.GetChildContainer().GetChildContainer();

            // Act
            var result = grandchild.Resolve<IThing<object>>();

            // Assert
            Assert.IsInstanceOfType(result, typeof(DefaultThing<object>));
        }

        [TestMethod]
        public void CanResolve_OpenGenericRegisteredWithFactory_ReturnsTrue()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IThing<>), (c, p) => new DefaultThing<object>());

            // Act
            var canResolve = container.CanResolve<IThing<object>>();

            // Assert
            Assert.IsTrue(canResolve);
        }

        [TestMethod]
        public void CanResolve_OpenGenericRegisteredWithConstructor_ReturnsTrue()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IThing<>), typeof(DefaultThing<>)).UsingConstructor(() => new DefaultThing<object>());

            // Act
            var canResolve = container.CanResolve<IThing<object>>();

            // Assert
            Assert.IsTrue(canResolve);
        }

        #endregion

        private static IList<T> ResolveFromManyThreads<T>(Func<T> resolve)
        {
            const int threads = 8;
            using (var barrier = new Barrier(threads))
            {
                var tasks = Enumerable.Range(0, threads)
                    .Select(_ => Task.Factory.StartNew(() =>
                    {
                        barrier.SignalAndWait();
                        return resolve();
                    }, TaskCreationOptions.LongRunning))
                    .ToArray();

                Task.WaitAll(tasks);

                return tasks.Select(t => t.Result).ToList();
            }
        }

        private interface ISlowClass
        {
        }

        private class SlowClass : ISlowClass
        {
            public SlowClass()
            {
                Thread.Sleep(20);
            }
        }

        private class ClassWithEnumerableOfInt
        {
            public ClassWithEnumerableOfInt(IEnumerable<int> numbers)
            {
            }
        }

        private class DisposableClass : IDisposable
        {
            public bool IsDisposed { get; private set; }

            public void Dispose()
            {
                IsDisposed = true;
            }
        }

        private class ThingWithDependency<T> : IThing<T> where T : new()
        {
            public ThingWithDependency(ITestInterface dependency)
            {
            }

            public T Get()
            {
                return new T();
            }
        }

        private abstract class AbstractThing<T>
        {
        }
    }
}
