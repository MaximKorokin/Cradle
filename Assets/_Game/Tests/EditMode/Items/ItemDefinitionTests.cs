using Assets._Game.Scripts.Items;
using NUnit.Framework;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Items
{
    public sealed class ItemDefinitionTests
    {
        private ItemTestContext _context;
        private ItemDefinition _standaloneDefinition;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemTestContext();
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();

            if (_standaloneDefinition != null)
            {
                Object.DestroyImmediate(_standaloneDefinition);
            }
        }

        [Test]
        public void CreateInstance_NewDefinition_HasMaxAmountOne()
        {
            _standaloneDefinition = ScriptableObject.CreateInstance<ItemDefinition>();

            Assert.AreEqual(1, _standaloneDefinition.MaxAmount);
        }

        [TestCase("OnEnable")]
        [TestCase("OnValidate")]
        public void Validation_ZeroMaxAmount_LogsErrorAndSetsMaxAmountToOne(string methodName)
        {
            var definition = _context.CreateItem("Broken", 0);
            LogAssert.Expect(LogType.Error, new Regex("Item definition Broken has MaxAmount 0"));

            InvokeUnityMessage(definition, methodName);

            Assert.AreEqual(1, definition.MaxAmount);
        }

        private static void InvokeUnityMessage(ItemDefinition definition, string methodName)
        {
            var method = typeof(ItemDefinition).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            method.Invoke(definition, null);
        }
    }
}
