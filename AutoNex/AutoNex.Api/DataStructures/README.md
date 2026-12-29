# AutoNex DSA implementation

These structures and algorithms are implemented in C# and are used by the repair, inventory, and admin workflows.

| DSA | Implementation | AutoNex use |
| --- | --- | --- |
| Arrays and lists | `List<T>` | Service catalog, mechanic roster, repair-job collections, and algorithm result lists |
| FIFO queue | `CustomQueue<T>` | Normal pending bookings are processed in booking-submission order |
| Priority queue | `CustomPriorityQueue<T>` binary min-heap | Express bookings are scheduled by service date, then submission time |
| Stack | `CustomStack<T>` | Admin undo history is rebuilt from the database and reversed in LIFO order |
| Singly linked list | `SinglyLinkedList<T>` | Builds each repair's customer-visible progress timeline |
| Hash table | `CustomHashTable<Guid, RepairJob>` | Uses hashing and separate chaining to look up pending repair jobs by ID |
| Linear search | `LinearSearching.LinearSearchAll` | Searches unsorted admin repair records |
| Binary search | `BinarySearching.BinarySearch` | Looks up sorted service IDs and sorted part IDs |
| Bubble sort | `BubbleSort.Sort` | Optional booking-time order in the admin Bookings page |
| Insertion sort | `InsertionSort.Sort` | Orders the customer parts catalog by price |
| Merge sort | `MergeSort.Sort` | Optional estimate order in the admin Bookings page |

DSA workflow service files are named after the structures and algorithms they use:

- `Services/ArrayServiceCatalog.cs` uses an array-backed catalog with merge sort and linear/binary search.
- `DataStructures/CustomHashTable.cs` implements a resizable hash table with separate chaining for collisions.
- `Services/DictionaryRepairService.cs` uses the custom hash table with FIFO and priority queues.
- `Services/DsaRepairService.cs` integrates search, sorting, scheduling, and linked-list timelines into repair workflows.
- `Services/InsertionSortInventoryService.cs` uses insertion sort for the customer parts catalog.
- `Services/StackUndoService.cs` persists and processes the admin undo stack.

The admin undo stack only reverses mechanic assignments and inventory metadata edits. Booking decisions, stock purchases, and paid expenses are intentionally excluded because undoing those can affect booking or accounting history.
