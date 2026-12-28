using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TinyIoC.Tests
{
    [TestClass]
    public class TinyIoCSettingsTests
    {
        [TestMethod]
        public void ResolveOptions_Default_AttemptsUnregisteredTypesAndFailsOnMissingName()
        {
            // Arrange / Act
            var options = ResolveOptions.Default;

            // Assert
            Assert.AreEqual(UnregisteredResolutionActions.AttemptResolve, options.UnregisteredResolutionAction);
            Assert.AreEqual(NamedResolutionFailureActions.Fail, options.NamedResolutionFailureAction);
        }

        [TestMethod]
        public void ResolveOptions_FailNameNotFoundOnly_AttemptsUnregisteredTypesAndFailsOnMissingName()
        {
            // Arrange / Act
            var options = ResolveOptions.FailNameNotFoundOnly;

            // Assert
            Assert.AreEqual(UnregisteredResolutionActions.AttemptResolve, options.UnregisteredResolutionAction);
            Assert.AreEqual(NamedResolutionFailureActions.Fail, options.NamedResolutionFailureAction);
        }

        [TestMethod]
        public void ResolveOptions_FailUnregisteredAndNameNotFound_FailsOnBoth()
        {
            // Arrange / Act
            var options = ResolveOptions.FailUnregisteredAndNameNotFound;

            // Assert
            Assert.AreEqual(UnregisteredResolutionActions.Fail, options.UnregisteredResolutionAction);
            Assert.AreEqual(NamedResolutionFailureActions.Fail, options.NamedResolutionFailureAction);
        }

        [TestMethod]
        public void ResolveOptions_FailUnregisteredOnly_FailsOnUnregisteredTypesAndFallsBackToUnnamed()
        {
            // Arrange / Act
            var options = ResolveOptions.FailUnregisteredOnly;

            // Assert
            Assert.AreEqual(UnregisteredResolutionActions.Fail, options.UnregisteredResolutionAction);
            Assert.AreEqual(NamedResolutionFailureActions.AttemptUnnamedResolution, options.NamedResolutionFailureAction);
        }

        [TestMethod]
        public void NamedParameterOverloads_Default_IsEmpty()
        {
            // Arrange / Act
            var parameters = NamedParameterOverloads.Default;

            // Assert
            Assert.AreEqual(0, parameters.Count);
        }

        [TestMethod]
        public void FromIDictionary_NamedParameterOverloads_ReturnsSameInstance()
        {
            // Arrange
            IDictionary<string, object> parameters = new NamedParameterOverloads { { "name", "value" } };

            // Act
            var result = NamedParameterOverloads.FromIDictionary(parameters);

            // Assert
            Assert.AreSame(parameters, result);
        }
    }
}
