# Software of the game

Every real product that a player can use has its own folder here.

| Kind | Class to derive from | Example to copy |
| --- | --- | --- |
| Runs the shop: till, stock, shifts | `CrmSoftware` | `WaiterCloud/` |
| Designs the interior | `InteriorSoftware` | `VRoom/` |
| Finds people to hire | `HiringSoftware` | `EduDB/` |

Step by step instructions: https://coffee-shop.webart.work/en/developers/ (Ukrainian: https://coffee-shop.webart.work/developers/).

Short version: copy the folder that is most like your product (without the `.meta` files), rename the classes, change the words, the logo and the code, add one line to `SoftwareLibrary.cs`, run the tests, open a pull request. Change nothing outside your folder except that line. If the game itself has to change for you, open an issue first.
