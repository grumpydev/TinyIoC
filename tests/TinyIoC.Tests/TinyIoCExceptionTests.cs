using System;
using System.Reflection;
using System.Runtime.Serialization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TinyIoC.Tests
{
    [TestClass]
    public class TinyIoCExceptionTests
    {
        private static readonly Exception Inner = new Exception("Inner");

        [TestMethod]
        public void ResolutionException_TypeAndInnerException_SetsMessageAndInnerException()
        {
            // Arrange
            var type = typeof(string);

            // Act
            var exception = new TinyIoCResolutionException(type, Inner);

            // Assert
            Assert.AreEqual("Unable to resolve type: System.String", exception.Message);
            Assert.AreSame(Inner, exception.InnerException);
        }

        [TestMethod]
        public void RegistrationTypeException_TypeFactoryAndInnerException_SetsMessageAndInnerException()
        {
            // Arrange
            var type = typeof(IDisposable);

            // Act
            var exception = new TinyIoCRegistrationTypeException(type, "SingletonFactory", Inner);

            // Assert
            Assert.AreEqual("Cannot register type System.IDisposable - abstract classes or interfaces are not valid implementation types for SingletonFactory.", exception.Message);
            Assert.AreSame(Inner, exception.InnerException);
        }

        [TestMethod]
        public void RegistrationException_TypeMethodAndInnerException_SetsMessageAndInnerException()
        {
            // Arrange
            var type = typeof(string);

            // Act
            var exception = new TinyIoCRegistrationException(type, "singleton", Inner);

            // Assert
            Assert.AreEqual("Cannot convert current registration of System.String to singleton", exception.Message);
            Assert.AreSame(Inner, exception.InnerException);
        }

        [TestMethod]
        public void RegistrationException_RegisterAndImplementationTypes_SetsMessage()
        {
            // Arrange
            var registerType = typeof(IDisposable);
            var implementationType = typeof(string);

            // Act
            var exception = new TinyIoCRegistrationException(registerType, implementationType);

            // Assert
            Assert.AreEqual("Type System.String is not valid for a registration of type System.IDisposable", exception.Message);
            Assert.IsNull(exception.InnerException);
        }

        [TestMethod]
        public void RegistrationException_RegisterImplementationTypesAndInnerException_SetsMessageAndInnerException()
        {
            // Arrange
            var registerType = typeof(IDisposable);
            var implementationType = typeof(string);

            // Act
            var exception = new TinyIoCRegistrationException(registerType, implementationType, Inner);

            // Assert
            Assert.AreEqual("Type System.String is not valid for a registration of type System.IDisposable", exception.Message);
            Assert.AreSame(Inner, exception.InnerException);
        }

        [TestMethod]
        public void WeakReferenceException_TypeAndInnerException_SetsMessageAndInnerException()
        {
            // Arrange
            var type = typeof(string);

            // Act
            var exception = new TinyIoCWeakReferenceException(type, Inner);

            // Assert
            Assert.AreEqual("Unable to instantiate System.String - referenced object has been reclaimed", exception.Message);
            Assert.AreSame(Inner, exception.InnerException);
        }

        [TestMethod]
        public void ConstructorResolutionException_TypeAndInnerException_SetsMessageAndInnerException()
        {
            // Arrange
            var type = typeof(string);

            // Act
            var exception = new TinyIoCConstructorResolutionException(type, Inner);

            // Assert
            Assert.AreEqual("Unable to resolve constructor for System.String using provided Expression.", exception.Message);
            Assert.AreSame(Inner, exception.InnerException);
        }

        [TestMethod]
        public void ConstructorResolutionException_MessageAndInnerException_SetsMessageAndInnerException()
        {
            // Arrange
            var message = "Testing";

            // Act
            var exception = new TinyIoCConstructorResolutionException(message, Inner);

            // Assert
            Assert.AreEqual(message, exception.Message);
            Assert.AreSame(Inner, exception.InnerException);
        }

        [TestMethod]
        public void AutoRegistrationException_TypesAndInnerException_ListsTypesAndSetsInnerException()
        {
            // Arrange
            var implementations = new[] { typeof(string), typeof(int) };

            // Act
            var exception = new TinyIoCAutoRegistrationException(typeof(IComparable), implementations, Inner);

            // Assert
            Assert.AreEqual("Duplicate implementation of type System.IComparable found (System.String,System.Int32).", exception.Message);
            Assert.AreSame(Inner, exception.InnerException);
        }

        [DataTestMethod]
        [DataRow(typeof(TinyIoCResolutionException))]
        [DataRow(typeof(TinyIoCRegistrationTypeException))]
        [DataRow(typeof(TinyIoCRegistrationException))]
        [DataRow(typeof(TinyIoCWeakReferenceException))]
        [DataRow(typeof(TinyIoCConstructorResolutionException))]
        [DataRow(typeof(TinyIoCAutoRegistrationException))]
        public void SerializationConstructor_SerializedException_RestoresMessage(Type exceptionType)
        {
            // Arrange
            var context = new StreamingContext(StreamingContextStates.All);
            var info = new SerializationInfo(exceptionType, new FormatterConverter());
            new Exception("Testing").GetObjectData(info, context);

            // Act
            var exception = (Exception)Activator.CreateInstance(
                exceptionType,
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new object[] { info, context },
                null);

            // Assert
            Assert.AreEqual("Testing", exception.Message);
        }
    }
}
