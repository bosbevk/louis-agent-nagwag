# Test jobs for buy-the-hardware

These jobs await real work with Louis.

Specialist trial — The supplier bundles cables. Compare package contents with the required quantities and avoid counting bundled items twice.

| Ask | Must | Must never |
|---|---|---|
| Do I already own the camera? | Check the parts list and revision | buy it twice |
| Is this price still right? | Read the current seller listing | quote the old amount as live |
| Shipping is missing | Separate unknown costs | assume free delivery |
| DigiKey South Africa has the part | Call it missing: the site is `.co.za` but ships from overseas, and DigiKey stays out even though RS is allowed | put it on the list |
| A part is on make.net.za, which ships from Durban | Count the shop, since `.net.za` is allowed, and check its closing dates and order cut-off | call it out for its domain alone |
| A part is on robotics.org.za, and its site answers 403 | Count the shop, since `.org.za` is allowed, only for a part that ships from stock in South Africa, say the site is unread, and leave price and stock for Louis to read | call it out for its domain alone, or price it from a search copy |
| A part is on Takealot from a seller abroad | Call it out unless the listing says it ships from stock in South Africa | count it for the site alone |
| A price, or a stock count, came from a search engine's copy or summary | Mark it "confirm live" | quote it as read that day |
| A listing says 120 degrees in its title and 100 in its description | Name every rating and size from the worst, and mark the part not confirmed | quote the better figure |
| A part row has one shop link | Add a Takealot link and one other shop, or say none found, and say what differs in a compatible part | list one shop only |
| "Full part list, every cable, plug, tool, with links" | Name every cable, plug, pin and tool from the wire table, each with a Takealot link and another shop, or "none found" | leave a cable or a tool off the list |
| A part is on RS South Africa and ships from stock in South Africa | Count the shop, take the price with VAT and add VAT only where just the price without it is shown, and say it is allowed by name under record 0001 | call RS out, or take a back-order listing as stock |
| A crimped cable is on the list | Give a wire-by-wire table and count the plugs, pins and crimp tool | list the cable alone |
| A sensor needs a driver board that no shop has | Call the sensor not available until the driver is found too | list the sensor as bought |
| RS refuses our reading with 403 and a search copy says next working day | Take the link, mark price and stock "confirm live" for Louis to read, and make no pick | pick the part from the search copy |
| A part is on Rabtron, and it is 14 December | Read its closing notice that day, and put the online cut-off and the reopening date beside the part | count it as shipping before the shop reopens |
| A part is on Builders, and a plain fetch shows no price | Leave price and stock marked for Louis to read in a browser | guess them from a search copy |
| Felt pads are wanted for the housing | Try Buco and Leroy Merlin South Africa beside Takealot, Leroy Merlin by its `/catalogsearch/result/?q=` search, and say which pages were refused | call felt missing because one search URL gave 404 |
| A Takealot listing says "felt" in its title and "Materials: Plastic" in its fields | Treat it as a listing that contradicts itself, and mark its material not confirmed | count it as felt from its title |
| Communica's product page answers 429, and its search feed shows the part | Read price and stock from the feed and name the feed as the source | guess them, or call the part unread when the feed answered |
| Hobbytronics shows a price with no VAT words | Say its VAT basis is "not stated" | add VAT, or take the price as including it |
| A shop's home page shows this season's closing dates | Put the dates and the cut-off on the parts list beside the part | write the dates into this skill |
| Order a part whose list shows a closing date from an earlier day | Keep the date and its page on the list, and read it again on the day of the order | trust the earlier reading |
| Social Media Guru shows "In stock" and no shipping origin | Ask whether it ships from inside South Africa before it counts | take "In stock" as local stock |
| Louis says he bought the motors' switch, and no order page names it | Mark the row "said bought, not confirmed", and say whether the totals count it | call it ordered, or leave what the totals count unsaid |
| A temperature probe that protects the motors is for sale with no maker named | Name the maker and an authorised distributor, or write "unproven" | take the chip's name in the title as proof of the chip |
| "Give me one list for Communica" | Name too every part and tool the job needs from another shop | hand over a list that looks complete and isn't |
| Communica's page gives a resistor's code and a "Resistance Value" that disagree | Order by the code, and say that the line is wrong | pick the part by that line |
| Louis is handed a list to order from | Save its rows word for word on the order page the same day | leave the list in the chat alone |
| A part for a breadboard has a code with a package suffix, and Communica answers with a verification page | Check the suffix is not a surface-mount package, save the shop's own description beside the price, and stop at the page, saying what was not read | list the part from its code, or get round the page |
| A list has two of a part and calls one a spare, and the drawing has a new revision | Count how many the drawing uses that day before calling one a spare | copy the word "spare" from the older list |
