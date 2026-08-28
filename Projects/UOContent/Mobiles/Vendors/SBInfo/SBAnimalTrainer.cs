using System.Collections.Generic;

namespace Server.Mobiles
{
    public class SBAnimalTrainer : SBInfo
    {
        public override IShopSellInfo SellInfo { get; } = new InternalSellInfo();

        public override List<GenericBuyInfo> BuyInfo { get; } = new InternalBuyInfo();

        public class InternalBuyInfo : List<GenericBuyInfo>
        {
            public InternalBuyInfo()
            {
                Add(new AnimalBuyInfo(1, "a cat", typeof(Cat), 132, 10, 201, 0));
                Add(new AnimalBuyInfo(1, "a dog", typeof(Dog), 170, 10, 217, 0));
                Add(new AnimalBuyInfo(1, "a horse", typeof(Horse), 550, 10, 204, 0));
                Add(new AnimalBuyInfo(1, "a pack horse", typeof(PackHorse), 631, 10, 291, 0));
                Add(new AnimalBuyInfo(1, "a pack llama", typeof(PackLlama), 565, 10, 292, 0));
                Add(new AnimalBuyInfo(1, "a rabbit", typeof(Rabbit), 106, 10, 205, 0));

                    }
        }

        public class InternalSellInfo : GenericSellInfo
        {
        }
    }
}
