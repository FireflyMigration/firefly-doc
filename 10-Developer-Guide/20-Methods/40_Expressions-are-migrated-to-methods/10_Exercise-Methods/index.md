# Exercise - Methods

1.	In **ShowProduct**:  
2.	Mark the all the **if** statements inside the **OnSavingRow**.
3.  Using the <kbd>control</kbd><kbd>.</kbd> extract them to a new method, name it **InputValidation**.  
4.	Save changes to Git.
5.  Build and test.
5.  Change the last **if** statement:  
    1. Select **only the condition** inside the parentheses of the `if` (the **Relation Row Found** check, `!Relations[Categories].RowFound`). Don't select the whole `if` statement.
    2. Using <kbd>control</kbd><kbd>.</kbd> extract it to a new method, name it **ValidateCategoryID**.
    3. Notice the **bool** returning value.
    4. Notice the use of **return** in the method.

    > **Tip:** If you extract a whole *statement* (like the entire `if`), the new method is `void` and has no `return`. If you extract an *expression* (a condition that is true or false), the new method returns a value, here a `bool`.

    The result should look like this:
    ```csharp
    if (ValidateCategoryID())
        Message.ShowError("Please enter a valid category");

    bool ValidateCategoryID()
    {
        return !Relations[Categories].RowFound;
    }
    ```
6.	Save changes to Git.
8.  Build and test.
7.  Add **region** around the two new methods name it **expressions**
8.  Notice:
    1. You can collapse the region and expend it back.
    2. You can hover with the mouse over the collapse region to look at the code.
9.  Change the **ValidateCategoryID()** method to a one line method
10. Save changes to Git.
13. Build and test