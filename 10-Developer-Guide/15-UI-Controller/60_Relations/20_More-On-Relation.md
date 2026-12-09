In this article We'll:
* Explain that `RelationType.Find` is the default, so no need to specify it
* Show how to use Sort in the context of a Relation
* Show how you can set more properties to a relation, or Query information about a relation using `Relations[Shippers]` syntax. 
* When the relation returns more than one row - only the first row that matches the condition will be used by the controller


### Example

```csdiff
public ShowOrders()
{
...
   Relations.Add(Shippers, RelationType.Find, Shippers.ShipperID.IsEqualTo(Orders.ShipVia), Shippers.SortByPK_Shippers);
+  Relations[Shippers].OrderBy.Reversed = true;
}
```

### When does the sort of a relation matter?

The sort (and `Reversed`) only matters when the relation can match **more than one** row, because the controller uses only the first matching row, and the sort decides which row that is.

In the example above, many orders point to one shipper (`ShipperID` is the primary key), so each order matches exactly one `Shippers` row. Sorting that relation, or reversing it, changes nothing - the example only demonstrates the syntax.

A case where it does matter is getting a customer's **last order**. In a controller whose main table is `Customers`, one customer matches many orders:

```csdiff
Relations.Add(Orders, Orders.CustomerID.IsEqualTo(Customers.CustomerID), Orders.SortByCustomerID);
+Relations[Orders].OrderBy.Reversed = true;
```

`SortByCustomerID` sorts by `CustomerID` and then `OrderDate`, so without `Reversed` the relation returns the customer's **oldest** order; with `Reversed = true` it returns the **latest** one.

---
<iframe width="560" height="315" src="https://www.youtube.com/embed/9ifSzrZNh4U?list=PL1DEQjXG2xnKwhPzEwuvVkEL7a_D9-pkL" frameborder="0" allowfullscreen></iframe>

---

 