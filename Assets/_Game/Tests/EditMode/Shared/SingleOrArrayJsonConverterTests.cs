using Assets._Game.Scripts.Infrastructure.Persistence;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Shared
{
    public sealed class SingleOrArrayJsonConverterTests
    {
        [Test]
        public void Deserialize_Array_ReadsAllItems()
        {
            var json = "{\"InstanceData\":[{\"Type\":\"a\"},{\"Type\":\"b\"}]}";

            var save = JsonConvert.DeserializeObject<ItemStackSave>(json);

            Assert.AreEqual(2, save.InstanceData.Length);
            Assert.AreEqual("b", save.InstanceData[1].Type);
        }

        [Test]
        public void Deserialize_SingleObject_WrapsItIntoArray()
        {
            var json = "{\"InstanceData\":{\"Type\":\"a\",\"Json\":\"{}\"}}";

            var save = JsonConvert.DeserializeObject<ItemStackSave>(json);

            Assert.AreEqual(1, save.InstanceData.Length);
            Assert.AreEqual("a", save.InstanceData[0].Type);
        }

        [Test]
        public void Deserialize_Null_KeepsNull()
        {
            var json = "{\"InstanceData\":null}";

            var save = JsonConvert.DeserializeObject<ItemStackSave>(json);

            Assert.IsNull(save.InstanceData);
        }

        [Test]
        public void SerializeThenDeserialize_Array_RoundTrips()
        {
            var original = new ItemStackSave
            {
                ItemDefinitionId = "sword",
                Amount = 1,
                InstanceData = new[] { new EncodedSaveData { Type = "enchant", Json = "{\"Level\":2}" } },
            };

            var copy = JsonConvert.DeserializeObject<ItemStackSave>(JsonConvert.SerializeObject(original));

            Assert.AreEqual("enchant", copy.InstanceData[0].Type);
            Assert.AreEqual("{\"Level\":2}", copy.InstanceData[0].Json);
        }
    }
}
