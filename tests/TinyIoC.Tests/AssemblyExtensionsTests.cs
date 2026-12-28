using System;
using System.IO;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TinyIoC.Tests
{
    [TestClass]
    public class AssemblyExtensionsTests
    {
        [TestMethod]
        public void SafeGetTypes_LoadableAssembly_ReturnsItsTypes()
        {
            // Arrange
            var assembly = typeof(AssemblyExtensionsTests).Assembly;

            // Act
            var types = assembly.SafeGetTypes();

            // Assert
            CollectionAssert.AreEquivalent(assembly.GetTypes(), types);
        }

        [TestMethod]
        public void SafeGetTypes_FileNotFound_ReturnsNoTypes()
        {
            // Arrange
            var assembly = new ThrowingAssembly(new FileNotFoundException());

            // Act
            var types = assembly.SafeGetTypes();

            // Assert
            Assert.AreEqual(0, types.Length);
        }

        [TestMethod]
        public void SafeGetTypes_NotSupported_ReturnsNoTypes()
        {
            // Arrange
            var assembly = new ThrowingAssembly(new NotSupportedException());

            // Act
            var types = assembly.SafeGetTypes();

            // Assert
            Assert.AreEqual(0, types.Length);
        }

        [TestMethod]
        public void SafeGetTypes_SomeTypesFailToLoad_ReturnsTheLoadedTypes()
        {
            // Arrange
            var loadException = new ReflectionTypeLoadException(
                new[] { typeof(string), null, typeof(int) },
                new Exception[] { new TypeLoadException() });
            var assembly = new ThrowingAssembly(loadException);

            // Act
            var types = assembly.SafeGetTypes();

            // Assert
            CollectionAssert.AreEqual(new[] { typeof(string), typeof(int) }, types);
        }

        [TestMethod]
        public void SafeGetTypes_UnexpectedException_Throws()
        {
            // Arrange
            var expected = new InvalidDataException();
            var assembly = new ThrowingAssembly(expected);

            // Act
            var actual = AssertHelper.ThrowsException<InvalidDataException>(() => assembly.SafeGetTypes());

            // Assert
            Assert.AreSame(expected, actual);
        }

        private class ThrowingAssembly : Assembly
        {
            private readonly Exception _exception;

            public ThrowingAssembly(Exception exception)
            {
                _exception = exception;
            }

            public override Type[] GetTypes()
            {
                throw _exception;
            }
        }
    }
}
