using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TinyIoC.Tests.TestData;

namespace TinyIoC.Tests
{
    // https://github.com/grumpydev/TinyIoC/issues/33
    [TestClass]
    public class TinyIoCOpenGenericSingletonTests
    {
        [TestMethod]
        public void Resolve_TwoClosedTypes_ReturnsInstanceOfEachClosedType()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IRepository<>), typeof(Repository<>));

            // Act
            var customers = container.Resolve<IRepository<Customer>>();
            var orders = container.Resolve<IRepository<Order>>();

            // Assert
            Assert.IsInstanceOfType(customers, typeof(Repository<Customer>));
            Assert.IsInstanceOfType(orders, typeof(Repository<Order>));
        }

        [TestMethod]
        public void Resolve_SameClosedTypeAfterAnother_ReturnsSameInstance()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IRepository<>), typeof(Repository<>)).AsSingleton();
            var customers = container.Resolve<IRepository<Customer>>();
            var orders = container.Resolve<IRepository<Order>>();

            // Act
            var customersAgain = container.Resolve<IRepository<Customer>>();
            var ordersAgain = container.Resolve<IRepository<Order>>();

            // Assert
            Assert.AreSame(customers, customersAgain);
            Assert.AreSame(orders, ordersAgain);
        }

        [TestMethod]
        public void Resolve_ClassRegisteredAsSingleton_ReturnsInstanceOfEachClosedType()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(Repository<>)).AsSingleton();

            // Act
            var customers = container.Resolve<Repository<Customer>>();
            var customersAgain = container.Resolve<Repository<Customer>>();
            var orders = container.Resolve<Repository<Order>>();

            // Assert
            Assert.AreSame(customers, customersAgain);
            Assert.IsInstanceOfType(orders, typeof(Repository<Order>));
        }

        [TestMethod]
        public void Resolve_SameTypeArgumentsInDifferentOrder_ReturnsInstanceOfEachClosedType()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IMap<,>), typeof(Map<,>));

            // Act
            var customerToOrder = container.Resolve<IMap<Customer, Order>>();
            var orderToCustomer = container.Resolve<IMap<Order, Customer>>();

            // Assert
            Assert.IsInstanceOfType(customerToOrder, typeof(Map<Customer, Order>));
            Assert.IsInstanceOfType(orderToCustomer, typeof(Map<Order, Customer>));
        }

        [TestMethod]
        public void Resolve_NamedAndUnnamedRegistrations_KeepsSeparateInstances()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IRepository<>), typeof(Repository<>));
            container.Register(typeof(IRepository<>), typeof(Repository<>), "Named");

            // Act
            var unnamed = container.Resolve<IRepository<Customer>>();
            var named = container.Resolve<IRepository<Customer>>("Named");
            var namedOrders = container.Resolve<IRepository<Order>>("Named");

            // Assert
            Assert.AreNotSame(unnamed, named);
            Assert.AreSame(named, container.Resolve<IRepository<Customer>>("Named"));
            Assert.IsInstanceOfType(namedOrders, typeof(Repository<Order>));
        }

        [TestMethod]
        public void Resolve_ClassDependingOnTwoClosedTypes_InjectsInstanceOfEachClosedType()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IRepository<>), typeof(Repository<>));

            // Act
            var service = container.Resolve<OrderService>();

            // Assert
            Assert.AreSame(container.Resolve<IRepository<Customer>>(), service.Customers);
            Assert.AreSame(container.Resolve<IRepository<Order>>(), service.Orders);
        }

        [TestMethod]
        public void Resolve_ConstructorResolvesAnotherClosedType_ReturnsInstanceOfEachClosedType()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IRepository<>), typeof(RepositoryUsingOrders<>));

            // Act
            var customers = (RepositoryUsingOrders<Customer>)container.Resolve<IRepository<Customer>>();

            // Assert
            Assert.AreSame(container.Resolve<IRepository<Order>>(), customers.Orders);
        }

        [TestMethod]
        public void Resolve_FromChildContainer_SharesInstanceOfEachClosedTypeWithParent()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IRepository<>), typeof(Repository<>));
            var child = container.GetChildContainer();

            // Act
            var customersFromChild = child.Resolve<IRepository<Customer>>();
            var ordersFromChild = child.Resolve<IRepository<Order>>();

            // Assert
            Assert.AreSame(container.Resolve<IRepository<Customer>>(), customersFromChild);
            Assert.AreSame(container.Resolve<IRepository<Order>>(), ordersFromChild);
        }

        [TestMethod]
        public void Resolve_FromManyThreads_ConstructsOneInstanceOfEachClosedType()
        {
            // Arrange
            const int threads = 8;
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IRepository<>), typeof(SlowRepository<>));
            var barrier = new Barrier(threads);

            // Act
            var tasks = Enumerable.Range(0, threads)
                .Select(i => Task.Factory.StartNew(() =>
                {
                    barrier.SignalAndWait();
                    return i % 2 == 0
                        ? container.Resolve(typeof(IRepository<Customer>))
                        : container.Resolve(typeof(IRepository<Order>));
                }, TaskCreationOptions.LongRunning))
                .ToArray();
            Task.WaitAll(tasks);

            // Assert
            var instances = tasks.Select(t => t.Result).Distinct().ToList();
            Assert.AreEqual(2, instances.Count);
            Assert.AreEqual(1, instances.OfType<SlowRepository<Customer>>().Count());
            Assert.AreEqual(1, instances.OfType<SlowRepository<Order>>().Count());
        }

        [TestMethod]
        public void Resolve_FirstAttemptFailed_SucceedsOnceDependencyIsRegistered()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IRepository<>), typeof(ValidatedRepository<>));
            AssertHelper.ThrowsException<TinyIoCResolutionException>(() => container.Resolve<IRepository<Customer>>());

            // Act
            container.Register<IValidator<Customer>, CustomerValidator>();
            var customers = container.Resolve<IRepository<Customer>>();

            // Assert
            Assert.IsInstanceOfType(customers, typeof(ValidatedRepository<Customer>));
        }

        [TestMethod]
        public void CanResolve_OnlyOneClosedTypeResolved_ReturnsTrueForThatTypeOnly()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IRepository<>), typeof(ValidatedRepository<>));
            container.Register<IValidator<Customer>, CustomerValidator>();
            container.Resolve<IRepository<Customer>>();

            // Act
            var canResolveCustomers = container.CanResolve<IRepository<Customer>>();
            var canResolveOrders = container.CanResolve<IRepository<Order>>();

            // Assert
            Assert.IsTrue(canResolveCustomers);
            Assert.IsFalse(canResolveOrders);
        }

        [TestMethod]
        public void Dispose_TwoClosedTypesResolved_DisposesEachInstanceOnce()
        {
            // Arrange
            var container = UtilityMethods.GetContainer();
            container.Register(typeof(IRepository<>), typeof(DisposableRepository<>));
            var customers = (DisposableRepository<Customer>)container.Resolve<IRepository<Customer>>();
            var orders = (DisposableRepository<Order>)container.Resolve<IRepository<Order>>();

            // Act
            container.Dispose();

            // Assert
            Assert.AreEqual(1, customers.DisposeCount);
            Assert.AreEqual(1, orders.DisposeCount);
        }

        private interface IRepository<T>
        {
        }

        private class Repository<T> : IRepository<T>
        {
        }

        private class SlowRepository<T> : IRepository<T>
        {
            public SlowRepository()
            {
                Thread.Sleep(20);
            }
        }

        private class DisposableRepository<T> : IRepository<T>, IDisposable
        {
            public int DisposeCount { get; private set; }

            public void Dispose()
            {
                DisposeCount++;
            }
        }

        private class RepositoryUsingOrders<T> : IRepository<T>
        {
            public IRepository<Order> Orders { get; private set; }

            public RepositoryUsingOrders(TinyIoCContainer container)
            {
                if (typeof(T) != typeof(Order))
                    Orders = container.Resolve<IRepository<Order>>();
            }
        }

        private class ValidatedRepository<T> : IRepository<T>
        {
            public ValidatedRepository(IValidator<T> validator)
            {
            }
        }

        private interface IValidator<T>
        {
        }

        private class CustomerValidator : IValidator<Customer>
        {
        }

        private interface IMap<TFrom, TTo>
        {
        }

        private class Map<TFrom, TTo> : IMap<TFrom, TTo>
        {
        }

        private class OrderService
        {
            public IRepository<Customer> Customers { get; private set; }

            public IRepository<Order> Orders { get; private set; }

            public OrderService(IRepository<Customer> customers, IRepository<Order> orders)
            {
                Customers = customers;
                Orders = orders;
            }
        }

        private class Customer
        {
        }

        private class Order
        {
        }
    }
}
