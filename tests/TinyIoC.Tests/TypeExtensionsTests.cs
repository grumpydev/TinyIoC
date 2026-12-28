using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;

#if !NETFX_CORE
using Microsoft.VisualStudio.TestTools.UnitTesting;
#else
using Microsoft.VisualStudio.TestPlatform.UnitTestFramework;
#endif

namespace TinyIoC.Tests.TypeExtensions
{
    public interface ITestInterface
    {
    }

    public class ClassImplementingITestInterface : ITestInterface
    {
    }

    public class AnotherClassImplementingITestInterface : ITestInterface
    {
        
    }

    public class ClassNotImplementingITestInterface
    {
    }

    [TestClass]
    public class TypeExtensionsTests
    {
        [TestMethod]
        public void GetGenericMethod_RegisterOneGenericParameterNoParameters_ReturnsCorrectMethod()
        {
            var firstGenericParameter = typeof(ClassNotImplementingITestInterface);

            var method = typeof(TinyIoCContainer).GetGenericMethod(
                BindingFlags.Public | BindingFlags.Instance, 
                "Register", 
                new Type[] {firstGenericParameter}, 
                new Type[] { }
                );

            Assert.IsInstanceOfType(method, typeof(MethodInfo));
            Assert.IsTrue(method.IsGenericMethod);
            Assert.AreEqual(0, method.GetParameters().Length);
            Assert.AreEqual(1, method.GetGenericArguments().Length);
            Assert.AreEqual(firstGenericParameter, method.GetGenericArguments()[0]);
        }

        [TestMethod]
        public void GetGenericMethod_RegisterTwoAcceptableGenericParameterNoParameters_ReturnsCorrectMethod()
        {
            var firstGenericParameter = typeof(ITestInterface);
            var secondGenericParameter = typeof(ClassImplementingITestInterface);

            var method = typeof(TinyIoCContainer).GetGenericMethod(
                BindingFlags.Public | BindingFlags.Instance,
                "Register",
                new Type[] { firstGenericParameter, secondGenericParameter },
                new Type[] { }
                );

            Assert.IsInstanceOfType(method, typeof(MethodInfo));
            Assert.IsTrue(method.IsGenericMethod);
            Assert.AreEqual(0, method.GetParameters().Length);
            Assert.AreEqual(2, method.GetGenericArguments().Length);
            Assert.AreEqual(firstGenericParameter, method.GetGenericArguments()[0]);
            Assert.AreEqual(secondGenericParameter, method.GetGenericArguments()[1]);
        }

        [TestMethod]
        public void GetGenericMethod_TwiceWithDifferentGenericParamters_ReturnsCorrectMethods()
        {
            var methodOneFirstGenericParameter = typeof(ITestInterface);
            var methodOneSecondGenericParameter = typeof(ClassImplementingITestInterface);
            var methodTwoFirstGenericParameter = typeof(ITestInterface);
            var methodTwoSecondGenericParameter = typeof(AnotherClassImplementingITestInterface);

            var methodOne = typeof(TinyIoCContainer).GetGenericMethod(
                BindingFlags.Public | BindingFlags.Instance,
                "Register",
                new Type[] { methodOneFirstGenericParameter, methodOneSecondGenericParameter },
                new Type[] { });
            var methodTwo = typeof(TinyIoCContainer).GetGenericMethod(
                BindingFlags.Public | BindingFlags.Instance,
                "Register",
                new Type[] { methodTwoFirstGenericParameter, methodTwoSecondGenericParameter },
                new Type[] { });

            Assert.IsInstanceOfType(methodOne, typeof(MethodInfo));
            Assert.IsTrue(methodOne.IsGenericMethod);
            Assert.AreEqual(0, methodOne.GetParameters().Length);
            Assert.AreEqual(2, methodOne.GetGenericArguments().Length);
            Assert.AreEqual(methodOneFirstGenericParameter, methodOne.GetGenericArguments()[0]);
            Assert.AreEqual(methodOneSecondGenericParameter, methodOne.GetGenericArguments()[1]);
            Assert.IsInstanceOfType(methodTwo, typeof(MethodInfo));
            Assert.IsTrue(methodTwo.IsGenericMethod);
            Assert.AreEqual(0, methodTwo.GetParameters().Length);
            Assert.AreEqual(2, methodTwo.GetGenericArguments().Length);
            Assert.AreEqual(methodTwoFirstGenericParameter, methodTwo.GetGenericArguments()[0]);
            Assert.AreEqual(methodTwoSecondGenericParameter, methodTwo.GetGenericArguments()[1]);
        }

        [TestMethod]
        public void GetGenericMethod_RegisterTwoUnacceptableGenericParameterNoParameters_Throws()
        {
            try
            {
                var method = typeof(TinyIoCContainer).GetGenericMethod(
                    BindingFlags.Public | BindingFlags.Instance,
                    "Register",
                    new Type[] { typeof(ITestInterface), typeof(ClassNotImplementingITestInterface) },
                    new Type[] { }
                    );

                Assert.Fail();
            }
            catch (System.ArgumentException)
            {
            }
        }

        [TestMethod]
        public void GetGenericMethod_RegisterTwoAcceptableGenericParameterMethodParameters_ReturnsCorrectMethod()
        {
            var firstGenericParameter = typeof(ITestInterface);
            var secondGenericParameter = typeof(ClassImplementingITestInterface);
            var firstParameter = typeof(string);

            var method = typeof(TinyIoCContainer).GetGenericMethod(
                BindingFlags.Public | BindingFlags.Instance,
                "Register",
                new Type[] { firstGenericParameter, secondGenericParameter },
                new Type[] { firstParameter }
                );

            Assert.IsInstanceOfType(method, typeof(MethodInfo));
            Assert.IsTrue(method.IsGenericMethod);
            Assert.AreEqual(1, method.GetParameters().Length);
            Assert.AreEqual(firstParameter, method.GetParameters()[0].ParameterType);
            Assert.AreEqual(2, method.GetGenericArguments().Length);
            Assert.AreEqual(firstGenericParameter, method.GetGenericArguments()[0]);
            Assert.AreEqual(secondGenericParameter, method.GetGenericArguments()[1]);
        }

        [TestMethod]
        public void GetGenericMethod_RegisterWithGenericTypeAsAMethodParameter_ReturnsCorrectMethod()
        {
            var firstGenericParameter = typeof(ITestInterface);
            var secondGenericParameter = typeof(ClassImplementingITestInterface);
            var firstParameter = typeof(ClassImplementingITestInterface);

            var method = typeof(TinyIoCContainer).GetGenericMethod(
                BindingFlags.Public | BindingFlags.Instance,
                "Register",
                new Type[] { firstGenericParameter, secondGenericParameter },
                new Type[] { firstParameter }
                );

            Assert.IsInstanceOfType(method, typeof(MethodInfo));
            Assert.IsTrue(method.IsGenericMethod);
            Assert.AreEqual(1, method.GetParameters().Length);
            Assert.AreEqual(firstParameter, method.GetParameters()[0].ParameterType);
            Assert.AreEqual(2, method.GetGenericArguments().Length);
            Assert.AreEqual(firstGenericParameter, method.GetGenericArguments()[0]);
            Assert.AreEqual(secondGenericParameter, method.GetGenericArguments()[1]);
        }

        [TestMethod]
        public void GetGenericMethod_NoMatchingMethod_ReturnsNull()
        {
            // Arrange
            var genericParameters = new Type[] { typeof(ITestInterface) };

            // Act
            var method = typeof(TinyIoCContainer).GetGenericMethod(
                BindingFlags.Public | BindingFlags.Instance,
                "NoSuchMethod",
                genericParameters,
                new Type[] { });

            // Assert
            Assert.IsNull(method);
        }

        [TestMethod]
        public void GetGenericMethod_SameArgumentsTwice_ReturnsCachedMethod()
        {
            // Arrange
            Func<MethodInfo> getMethod = () => typeof(TinyIoCContainer).GetGenericMethod(
                BindingFlags.Public | BindingFlags.Instance,
                "Register",
                new Type[] { typeof(ClassImplementingITestInterface) },
                new Type[] { typeof(string) });

            // Act
            var first = getMethod();
            var second = getMethod();

            // Assert
            Assert.AreSame(first, second);
        }

        [TestMethod]
        public void GetGenericMethod_MoreThanOneMatchingMethod_Throws()
        {
            // Arrange
            var sourceType = typeof(ClassWithAmbiguousMethods);

            // Act
            Action getMethod = () => sourceType.GetGenericMethod(
                BindingFlags.Public | BindingFlags.Instance,
                "Method",
                new Type[] { typeof(int) },
                new Type[] { typeof(int) });

            // Assert
            AssertHelper.ThrowsException<AmbiguousMatchException>(getMethod);
        }

        private class ClassWithAmbiguousMethods
        {
            public void Method<T>(T value)
            {
            }

            public void Method<T>(int value)
            {
            }
        }
    }
}
