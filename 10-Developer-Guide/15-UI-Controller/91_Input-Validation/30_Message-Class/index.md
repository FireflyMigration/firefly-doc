In this page we'll review the different methods of the `Message` class:

| Method | What it does | Stops the flow? |
|---|---|---|
| `Message.ShowError("text")` | Shows the message in an **error message box**. | **Yes.** In `OnSavingRow` the row is not saved and the user can't move on until the value is fixed. |
| `Message.ShowErrorInStatusBar("text")` | Shows the error in the **status bar** at the bottom of the window, with no message box. | **Yes**, the same as `ShowError`. |
| `Message.ShowWarning("text")` | Shows the message in a **warning message box**. | **No.** It only informs the user, who can continue, and the row is saved. |
| `Message.ShowWarningInStatusBar("text")` | Shows the warning in the **status bar**, with no message box. | **No**, the same as `ShowWarning`. |

**In short:**
* An **error** says "this is wrong, fix it". It stops the save.
* A **warning** says "just so you know". It never stops the user.
* Use the **status bar** versions for a quieter message that doesn't interrupt the user with a message box.

Example:

```csharp
protected override void OnSavingRow()
{
    if (Orders.ShipName == "")
        Message.ShowError("Ship name is required");        // can't save
    if (Orders.Freight < 10)
        Message.ShowWarningInStatusBar("Low freight");     // saves anyway
}
```


---
<iframe width="560" height="315" src="https://www.youtube.com/embed/ogUjXIBsygI?list=PL1DEQjXG2xnL1VKb5GvdDwxJeym7Uj6S3" frameborder="0" allowfullscreen></iframe>

