using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TinyIoC.Tests.TestData;

namespace TinyIoC.Tests
{
    [TestClass]
    public class TinyIoCAutoRegisterTests
    {
        private static readonly Func<Type, bool> OnlyShapes = type => typeof(IShape).IsAssignableFrom(type);

        [TestMethod]
        public void AutoRegister_PredicateOnly_RegistersOnlyMatchingTypes()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            container.AutoRegister(type => type == typeof(IShape) || type == typeof(Square));

            // Assert
            Assert.IsInstanceOfType(container.Resolve<IShape>(), typeof(Square));
            Assert.IsFalse(container.CanResolve<Circle>(ResolveOptions.FailUnregisteredAndNameNotFound));
        }

        [TestMethod]
        public void AutoRegister_DuplicateActionRegisterSingle_RegistersTypesInAppDomain()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            container.AutoRegister(DuplicateImplementationActions.RegisterSingle);

            // Assert
            Assert.AreEqual(1, container.ResolveAll<IShape>().Count());
        }

        [TestMethod]
        public void AutoRegister_DuplicateActionFail_ThrowsForDuplicateImplementations()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            Action autoRegister = () => container.AutoRegister(DuplicateImplementationActions.Fail);

            // Assert
            AssertHelper.ThrowsException<TinyIoCAutoRegistrationException>(autoRegister);
        }

        [TestMethod]
        public void AutoRegister_DuplicateActionFailAndPredicate_ListsDuplicateImplementations()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            var exception = AssertHelper.ThrowsException<TinyIoCAutoRegistrationException>(
                () => container.AutoRegister(DuplicateImplementationActions.Fail, OnlyShapes));

            // Assert
            StringAssert.Contains(exception.Message, typeof(IShape).FullName);
            StringAssert.Contains(exception.Message, typeof(Square).FullName);
            StringAssert.Contains(exception.Message, typeof(Circle).FullName);
        }

        [TestMethod]
        public void AutoRegister_DuplicateActionRegisterSingleAndPredicate_RegistersOneImplementation()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            container.AutoRegister(DuplicateImplementationActions.RegisterSingle, OnlyShapes);

            // Assert
            Assert.AreEqual(1, container.ResolveAll<IShape>().Count());
        }

        [TestMethod]
        public void AutoRegister_AssembliesDuplicateActionRegisterMultipleAndPredicate_RegistersEachImplementation()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            var assemblies = new[] { typeof(IShape).Assembly };

            // Act
            container.AutoRegister(assemblies, DuplicateImplementationActions.RegisterMultiple, OnlyShapes);

            // Assert
            var resolvedTypes = container.ResolveAll<IShape>(false).Select(shape => shape.GetType()).ToList();
            CollectionAssert.AreEquivalent(new[] { typeof(Square), typeof(Circle) }, resolvedTypes);
        }

        [TestMethod]
        public void AutoRegister_TypeWithoutPublicConstructor_IsNotRegistered()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();

            // Act
            container.AutoRegister(new[] { typeof(IHidden).Assembly }, type => typeof(IHidden).IsAssignableFrom(type));

            // Assert
            Assert.IsFalse(container.CanResolve<IHidden>());
        }

        // AutoRegister skips private nested types, so these are internal

        internal interface IShape
        {
        }

        internal class Square : IShape
        {
        }

        internal class Circle : IShape
        {
        }

        internal interface IHidden
        {
        }

        internal class Hidden : IHidden
        {
            private Hidden()
            {
            }
        }
    }
}
