# Using the Debug information in visual studio 
In this page we'll:
* Use <kbd>Shift + F12</kbd> key combination, to debug the current running code.
* Use the "Watch window" to explore the information about the current controller.
* See the value in the "Watch Window" for the following items for example:
  * `AllowUpdate` - to see if we can update in this controller
  * `From` - to see the main table of this controller
  * `Where` - to see the current filter of this controller
  * `OrderBy` - the sort of the current controller
  * `Relations` - to see the different relations and their info
  * `Columns` - to see the columns in this controller

* Explain how to uncheck the "Show External Code" menu item, to only see relevant information while we debug and avoid the "Symbol file not loaded" message in visual studio



### Why Shift+F12 and not the Pause button?

You can also stop a running application with the **Pause** (Break All) button in Visual Studio. It won't give you the controller's information:

* **Pause** stops the program at a random moment. Usually it is just waiting for you to click something, and at that point it is running Windows' own code, not C#. Visual Studio can't read your C# values there, so Watch shows *"Cannot evaluate expression because a native frame is on the top of the call stack."*
* **Shift+F12** is the program stopping *itself*, from inside C# code. So you can read your C# values in Watch, such as the current screen's `Where`, `OrderBy` and `Relations`.

**Shift+F12 only works while the application is running under the Visual Studio debugger** (start it with **F5**, *Start Debugging*). If you started it without the debugger (for example **Ctrl+F5** or by running the exe), the application shows the warning *"Visual Studio is not attached"* and nothing stops.

<iframe width="560" height="315" src="https://www.youtube.com/embed/u1mZ96tSHpE?list=PL1DEQjXG2xnKwhPzEwuvVkEL7a_D9-pkL" frameborder="0" allowfullscreen></iframe>

