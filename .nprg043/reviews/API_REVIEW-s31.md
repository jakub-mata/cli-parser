# Review of Parser library

# First impression of the project

The very beginning of diving into the library was surprisingly easy. The readme is well structured and offers good examples. 
Maybe I would be glad for some one unifying example that shows all the work necessary to use it instead of the lots of small ones.
User gets all the information for the easiest use of the parser. The problem is when I wanted to know more and use it for more complex things. 
Suddenly there was too much information, even in the readme. I had to deal with all the subcommands, global commands and its composition.
But on the other hand, a lot of the important details were not mentioned. There is a lot said about what the library can do but nowhere were said its limits.
I dont expect it to be said in the readme and maybe it is out of scope of this task. But without the implementation I could not really figure out the behaviour in some cases.

# High-level review of the library API

Like I said in the begining, the basics are what I would expect. Flags, options and positional arguments created using the builder pattern was convenient. 
When I tried playing with the subcommands to see if I can use it for the example I got totally lost. 
The short comments were not much help and I didnt have any idea how it would work with the options and arguments of the root command.
Also I didnt understand what for is there the ParseFunction. 
At the beginning I thought it is just for the result creation but from the code and comments it looks like it should actually parse the given arguments itself.
That would be wierd because that would effectively put all the work on the user.
Even if it is just a factory function for the settings, no way the library would scream when there are not enough parsers in the compile time.


Generally it seems to me that there will be many run time checks when there could be more compile time.
For example, the library will accept any type as argument type. 
I can create my own type and it wont be possible the library will parse it, but it will crash in runtime.

I would also mention the error handling. I strongly disagree that try catch blocks are clunky. 
Programmer uses exceptions on a daily bases. Why introduce new system that is, in my opinion, even clunkier, when you can use the one that everyone are used to?
In this system I have to do clunky switch or clunky if/else. And to be honest the error list doesnt make sense to me. 
When something is wrong in the parsing, the rest will be too because of the first problem.
And everyone would fix it from the begining anyway.

I already mentioned it, the comments are more or less good for understanding what is doing what. 
But in this situation they are the only specification of the contract and in this way they fail.
They dont specify the behaviour in the edge cases and what would be going on in combination with other components.
Also for some public methods they dont even exist.

# Writing numactl

Other what I already mentioned, the implementation of numactl was okey. 
The library doesnt offer exclusion of options, which is in my opinion good.
That should be the responsibility of user but it meant more work for me.
I wasnt sure how it would behave with multiple option arguments.
The subcommands looks like they would fit this situation. 
But the show and hardware options are really flag options that have aliases so I cant implement them using subcommands (which would solve the exclusion with running the command).
Also I dont think I can make nameless empty subcommand that would do the help part. 
So this thing needs the manual check that was really easier to make with just checking the input arguments instead of using the parser.

# Detailed comments

In the end I would like to mention some of the small things that kind of irritated me.
- The fluent syntax was nice touch but I didnt understand why it was made using constructor instead of a factory method. It was confusing mixing it together. 
- I would also name some method differently, like Map. Makes more sense to me to name it Build. Also instead filter, I would use validator.
- It is kind of redundant that I had to specify name, alias and if I wanted the other thing (long or short version) I had to add another alias. It would make more sense to use the name as one alias already.
- I really missed the compiletime check on the parsable types. Or some explicit way the user would make its own parser for his type but this looks like magic.
- I wonder if there would be an easy way to check if the result is empty. Maybe it is too specific for this situation but when there are a lot of option, it is a lot of manual checking.