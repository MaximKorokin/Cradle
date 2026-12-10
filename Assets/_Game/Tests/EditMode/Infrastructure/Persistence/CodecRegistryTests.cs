using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Infrastructure.Persistence.Codecs;
using Assets._Game.Scripts.Items;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Infrastructure.Persistence
{
    public sealed class CodecRegistryTests
    {
        [Test]
        public void Constructor_DuplicateCodecType_LogsErrorAndKeepsFirst()
        {
            var first = new NamedCodec("Same", "first");
            var second = new NamedCodec("Same", "second");
            LogAssert.Expect(LogType.Error, "Duplicate codec type 'Same' found in registry.");

            var registry = new CodecRegistry(new IDataCodec[] { first, second });

            Assert.AreEqual("first", registry.DecodeOrNull(new EncodedSaveData { Type = "Same" }));
        }

        [Test]
        public void EncodeOrNull_NullData_ReturnsNull()
        {
            var registry = new CodecRegistry(new IDataCodec[] { new EmptyCodec() });

            Assert.IsNull(registry.EncodeOrNull(null));
        }

        [Test]
        public void EncodeOrNull_NoMatchingCodec_ReturnsNull()
        {
            var registry = new CodecRegistry(new IDataCodec[] { new EmptyCodec() });

            Assert.IsNull(registry.EncodeOrNull(new EnchantInstanceData(1)));
        }

        [Test]
        public void EncodeOrNull_MatchingCodec_UsesItsType()
        {
            var registry = new CodecRegistry(new IDataCodec[] { new EmptyCodec(), new EnchantDataCodec() });

            var encoded = registry.EncodeOrNull(new EnchantInstanceData(3));

            Assert.AreEqual("Enchant", encoded.Type);
            Assert.AreEqual("3", encoded.Json);
        }

        [Test]
        public void DecodeOrNull_NullSaveOrUnknownType_ReturnsNull()
        {
            var registry = new CodecRegistry(new IDataCodec[] { new EmptyCodec() });

            Assert.IsNull(registry.DecodeOrNull(null));
            Assert.IsNull(registry.DecodeOrNull(new EncodedSaveData { Type = "Unknown", Json = "{}" }));
        }

        [Test]
        public void EmptyCodec_RoundTrip_ReturnsEmptyInstanceData()
        {
            var registry = new CodecRegistry(new IDataCodec[] { new EmptyCodec() });

            var encoded = registry.EncodeOrNull(new EmptyInstanceData());
            var decoded = registry.DecodeOrNull(encoded);

            Assert.AreEqual("Empty", encoded.Type);
            Assert.IsInstanceOf<EmptyInstanceData>(decoded);
        }

        [Test]
        public void EnchantCodec_DecodeWithoutItemDefinitionPayload_ReturnsNull()
        {
            var codec = new EnchantDataCodec();

            Assert.IsNull(codec.Decode(new EncodedSaveData { Type = codec.Type, Json = "2" }, null));
        }

        [Test]
        public void CooldownCodec_DecodeWithoutItemDefinitionPayload_ReturnsNull()
        {
            var codec = new CooldownDataCodec();

            Assert.IsNull(codec.Decode(new EncodedSaveData { Type = codec.Type, Json = "1.5" }, null));
        }

        [Test]
        public void QuestObjectiveCodec_RoundTrip_KeepsAmountAndPayload()
        {
            var registry = new CodecRegistry(new IDataCodec[] { new QuestObjectiveCodec() });

            var encoded = registry.EncodeOrNull(new QuestObjectiveProgressData(4, "wolf"));
            var decoded = registry.DecodeOrNull(encoded);

            Assert.AreEqual("QuestObjective", encoded.Type);
            Assert.IsInstanceOf<QuestObjectiveProgressData>(decoded);
            var data = (QuestObjectiveProgressData)decoded;
            Assert.AreEqual(4, data.CurrentAmount);
            Assert.AreEqual("wolf", data.Payload);
        }

        private sealed class NamedCodec : IDataCodec
        {
            private readonly string _result;

            public string Type { get; }

            public NamedCodec(string type, string result)
            {
                Type = type;
                _result = result;
            }

            public bool CanEncode(object data)
            {
                return false;
            }

            public EncodedSaveData Encode(object data)
            {
                return null;
            }

            public object Decode(EncodedSaveData save, object payload)
            {
                return _result;
            }
        }
    }
}
