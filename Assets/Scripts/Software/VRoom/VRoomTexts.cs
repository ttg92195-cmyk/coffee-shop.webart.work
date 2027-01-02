using System.Collections.Generic;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Every text of this software in Ukrainian. The English text is the key.</summary>
	public static class VRoomTexts
	{
		public static readonly IReadOnlyDictionary<string, string> Ukrainian = new Dictionary<string, string>
		{
			["VRoom"] = "VRoom",
			["Draw your coffee shop in 3D, paste its link here, look at it and order the workers."] = "Намалюйте кав’ярню у 3D, вставте посилання, перегляньте і замовте робітників.",
			["Paste the link or the id of a VRoom project"] = "Вставте посилання або id проєкту VRoom",
			["Small coffee shop"] = "Мала кав’ярня",
			["Medium coffee shop"] = "Середня кав’ярня",
			["Big coffee shop"] = "Велика кав’ярня",
			["VRoom has no project with this id"] = "У VRoom немає проєкту з таким id",
			["This project is private: share it by link in VRoom"] = "Це приватний проєкт: відкрийте доступ за посиланням у VRoom",
			["VRoom does not answer. Check the internet and try again."] = "VRoom не відповідає. Перевірте інтернет і спробуйте ще раз.",
			["Rooms in 3D"] = "Кімнати у 3D",
		};
	}
}
