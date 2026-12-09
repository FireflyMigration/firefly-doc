# Exercise - Creating a Simple Screen

1. First we will add **Northwind** to Git.
2. Click on the bottom right coroner of Visual Studio option **Add to Source Control**.

![Add to source Control](2019-01-09_16h29_34.png)

3. Click and select the option to add to Git.

![Git](2019-01-09_16h32_58.png)

4. After a bit of time the status bar will update and **Team Explorer** panel will open

![Status bar](2019-01-09_16h35_33.png)

5. Now your code is in local Git.
6. Change back to the **Solution Explorer** panel.

![Solution Explorer](2019-01-09_16h51_43.png)

6. Right click on the **Northwind** project, select **Add** then select **New Folder**, name the new folder **“Exercises”**.
7.  Right click **“Exercises”** and select **Add** then select **New Item**, an Add new Item screen will open.
8.  Select from the list to the left **Templates**, and from the list in the center of the screen select **UIController**
9.  In the **Name box** at the bottom of the screen type in the name **ShowProducts**.
10. Define the **Products** table at the beginning of the controller class.(drag and drop it, holding the **Shift** key just before the drop).
11.  In the **constructor** use the **From** to set the **Products** to be the class main table.
12.  Build the **Northwind** Project. (in the **Build** pulldown menu, select **Build Northwind**).
13.  Go to the OnLoad method find the call to the view use the F12 key to navigate to the view's code (`ShowProductsView.cs`). F12 opens the code, not the designer. Then open the Form Designer, either:  
    1.  Right-click the view file (`ShowProductsView.cs`) in the Solution Explorer and choose **View Designer**, or  
    1.  With the code file open, press <kbd>Shift</kbd> + <kbd>F7</kbd>. This switches between the code and the designer, and <kbd>F7</kbd> switches back.  
    
    Then, in the Form Designer:  
    1.  Setup the Toolbox if you did not do that early, by right clicking on the form, select "Setup Toolbox".  
    1.  Add a grid with the following columns:  
        1.  ProductID
        1.  ProductName
        1.  CategoryID
        1.  UnitPrice
        1.  UnitsInStock
        1.  UnitsOnOrder
1.  Expand the form width to show the entire grid. 
1.	Add a new menu entry to call this screen.
16. Save the changes to **Git** by clicking on the pencil icon in the status bar.

![Save To Git](2019-01-09_16h58_03.png)

1.	Build and test.
